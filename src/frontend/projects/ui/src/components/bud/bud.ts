import { A11yModule } from '@angular/cdk/a11y';
import {
  createFlexibleConnectedPositionStrategy,
  createOverlayRef,
  createRepositionScrollStrategy,
  OverlayRef,
} from '@angular/cdk/overlay';
import { TemplatePortal } from '@angular/cdk/portal';
import { NgTemplateOutlet } from '@angular/common';
import {
  afterNextRender,
  booleanAttribute,
  Component,
  computed,
  contentChildren,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  output,
  signal,
  TemplateRef,
  untracked,
  viewChild,
  ViewContainerRef,
} from '@angular/core';

import { Avatar } from '../../primitives/avatar/avatar';
import { Button } from '../../primitives/button/button';
import { Icon } from '../../primitives/icon/icon';
import type { IconName } from '../../primitives/icon/icons';
import { isOutside, ownsFocus } from '../../utils/overlay';

// The pointer may cross the button on its way, or leave the card for a moment
const HOVER_OPEN_DELAY = 120;
const HOVER_CLOSE_DELAY = 300;
// The closed card uncovers the button under a resting pointer: this is not a new hover
const HOVER_PAUSE = 400;
/** How far the card stands out of the button; the same as `--bud-gap` in the styles. */
const GAP = 6;

/** A page inside a section, for example one role of a list. */
export interface BudPage {
  /** Replaces the name of the section. */
  readonly heading: string;
  /** "Назад" has been pressed: the section shows its own content again and puts the focus there. */
  readonly closed: () => void;
}

export interface BudContext {
  /** Returns to the list of items: `<ng-template let-back="back">`. */
  readonly back: () => void;
  /**
   * Tells that the section shows a page of its own or, with `null`, its first content again. The section changes the
   * content in the same moment, then the size of the card follows it smoothly.
   */
  readonly turn: (page: BudPage | null) => void;
  readonly close: () => void;
}

/** An item of a `Bud`: it opens a section in the same card or acts at once. */
@Component({ selector: 'vyat-bud-item', template: '' })
export class BudItem {
  readonly label = input.required<string>();
  readonly icon = input.required<IconName>();
  /** Something new inside, in a word or a number. The icon of the item is then visible on the closed button. */
  readonly attention = input<string | number>();
  /** The content opened by the item. Without it the item only emits `chosen`. */
  readonly section = input<TemplateRef<BudContext>>();
  /** The card stays open after the action, so that its result is visible. */
  readonly keepOpen = input(false, { transform: booleanAttribute });
  /** A line above the item separates it from the previous ones. */
  readonly separated = input(false, { transform: booleanAttribute });

  readonly chosen = output();
}

/**
 * A round button that grows into a card with actions and sections. It opens under the pointer, on a click and from the
 * keyboard. The face is an icon or, without it, the picture or the first letter of `heading`.
 */
@Component({
  selector: 'vyat-bud',
  exportAs: 'vyatBud',
  imports: [A11yModule, Avatar, Button, Icon, NgTemplateOutlet],
  templateUrl: './bud.html',
  styleUrl: './bud.scss',
})
export class Bud {
  /** The name of the button for a screen reader. */
  readonly label = input.required<string>();
  readonly heading = input.required<string>();
  readonly details = input<string>();
  readonly icon = input<IconName>();
  readonly picture = input<string>();

  readonly opened = signal(false);

  /** The card is on the screen, also while it is closing. */
  protected readonly covered = signal(false);
  protected readonly items = contentChildren(BudItem);
  /** The item with the open section; when it disappears, for example with a lost permission, the list is shown again. */
  protected readonly current = computed(() => this.items().find((item) => item === this.selected()));
  /** Belongs to the open section and goes away together with it. */
  protected readonly page = linkedSignal<BudItem | undefined, BudPage | null>({
    source: this.current,
    computation: () => null,
  });
  protected readonly corner = signal<Corner>({ x: 'end', y: 'top' });
  /** The free space from the corner of the card to the edges of the screen: a bigger card would be moved off the button. */
  protected readonly space = signal<Size>({ width: 0, height: 0 });
  protected readonly marks = computed(() => this.items().filter((item) => item.attention()));
  protected readonly name = computed(() =>
    [this.label(), ...this.marks().map((item) => `${item.label()}: ${String(item.attention())}`)].join('. '),
  );
  protected readonly context: BudContext = {
    back: () => {
      this.back();
    },
    turn: (page) => {
      this.turn(page);
    },
    close: () => {
      this.close();
    },
  };

  private readonly injector = inject(Injector);
  private readonly container = inject(ViewContainerRef);
  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly card = viewChild.required<TemplateRef<unknown>>('card');
  private readonly surface = viewChild<ElementRef<HTMLElement>>('surface');

  private readonly selected = signal<BudItem | undefined>(undefined);

  private overlay?: OverlayRef;
  private closing?: OverlayRef;
  private animation?: Animation;
  private hoverTimer?: ReturnType<typeof setTimeout>;
  private closedAt = -HOVER_PAUSE;
  /** Opened by a click or from the keyboard: the card does not close when the pointer leaves it. */
  private pinned = false;

  constructor() {
    // The open section has disappeared together with the focus
    effect(() => {
      if (this.selected() && !this.current()) {
        untracked(() => {
          this.replace(undefined, '.item');
        });
      }
    });
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.hoverTimer);
      this.overlay?.dispose();
      this.closing?.dispose();
    });
  }

  open(): void {
    this.show();
    this.pin();
  }

  close(): void {
    this.closedAt = performance.now();
    this.hide();
  }

  protected onPointerEnter(event: PointerEvent): void {
    clearTimeout(this.hoverTimer);
    if (event.pointerType === 'mouse' && !this.overlay && performance.now() - this.closedAt >= HOVER_PAUSE) {
      this.hoverTimer = setTimeout(() => {
        this.show();
      }, HOVER_OPEN_DELAY);
    }
  }

  protected onPointerLeave(): void {
    clearTimeout(this.hoverTimer);
    if (this.overlay && !this.pinned) {
      this.hoverTimer = setTimeout(() => {
        this.hide();
      }, HOVER_CLOSE_DELAY);
    }
  }

  /** The button in the corner of the open card: the first click after a hover keeps the card open. */
  protected onFaceClick(): void {
    if (this.pinned) {
      this.close();
    } else {
      this.pin();
    }
  }

  protected choose(item: BudItem): void {
    if (item.section()) {
      this.pinned = true;
      this.replace(item, '.back');
    } else if (!item.keepOpen()) {
      // Before the action: a question asked by it takes the focus from the button and then returns it there
      this.close();
    }
    item.chosen.emit();
  }

  /** The button "Назад": one step at a time. */
  protected stepBack(): void {
    const page = this.page();
    if (page) {
      this.turn(null);
      page.closed();
    } else {
      this.back();
    }
  }

  protected back(): void {
    const index = this.items().findIndex((item) => item === this.current());
    this.replace(undefined, `.item:nth-of-type(${String(index + 1)})`);
  }

  private pin(): void {
    clearTimeout(this.hoverTimer);
    this.pinned = true;
    this.afterRender(() => {
      this.focus('.item');
    });
  }

  private show(): void {
    clearTimeout(this.hoverTimer);
    if (this.overlay) {
      return;
    }
    this.closing?.dispose();
    this.closing = undefined;
    this.pinned = false;
    this.selected.set(undefined);

    const trigger = this.trigger().nativeElement;
    const box = trigger.getBoundingClientRect();
    const { clientWidth, clientHeight } = document.documentElement;
    // The card grows to where there is more space
    const x = box.left + box.right < clientWidth ? 'start' : 'end';
    const y = box.top + box.bottom < clientHeight ? 'top' : 'bottom';
    this.corner.set({ x, y });
    this.space.set({
      width: x === 'start' ? clientWidth - box.left : box.right,
      height: y === 'top' ? clientHeight - box.top : box.bottom,
    });

    const overlay = createOverlayRef(this.injector, {
      positionStrategy: createFlexibleConnectedPositionStrategy(this.injector, trigger)
        .withPositions([
          {
            originX: x,
            originY: y,
            overlayX: x,
            overlayY: y,
            offsetX: x === 'start' ? -GAP : GAP,
            offsetY: y === 'top' ? -GAP : GAP,
          },
        ])
        .withFlexibleDimensions(false)
        .withViewportMargin(GAP)
        .withPush(),
      scrollStrategy: createRepositionScrollStrategy(this.injector),
    });
    this.overlay = overlay;
    overlay.attach(new TemplatePortal(this.card(), this.container));
    overlay.keydownEvents().subscribe((event) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        this.close();
      }
    });
    overlay.outsidePointerEvents().subscribe(({ target }) => {
      if (isOutside(target as Element, trigger)) {
        this.close();
      }
    });
    this.opened.set(true);
    this.covered.set(true);
    this.afterRender(() => {
      // The position is found for the full size, before the card starts to grow
      overlay.updatePosition();
      this.resize(this.closedSize());
    });
  }

  private hide(): void {
    clearTimeout(this.hoverTimer);
    const overlay = this.overlay;
    if (!overlay) {
      return;
    }
    // A card that has only been under the pointer never had the focus
    const { overlayElement } = overlay;
    if (this.pinned ? ownsFocus(overlayElement) : overlayElement.contains(document.activeElement)) {
      this.trigger().nativeElement.focus();
    }
    this.overlay = undefined;
    this.opened.set(false);
    const surface = this.surface()?.nativeElement;
    if (!surface) {
      overlay.dispose();
      this.covered.set(false);
      return;
    }
    const from = surface.getBoundingClientRect();
    this.closing = overlay;
    // The face returns to the corner, and the card shrinks to it
    this.selected.set(undefined);
    surface.inert = true;
    this.animate(surface, from, this.closedSize(), () => {
      overlay.dispose();
      // The card may have been opened again meanwhile
      if (this.closing === overlay) {
        this.closing = undefined;
        this.covered.set(false);
      }
    });
  }

  private replace(item: BudItem | undefined, focused: string): void {
    this.change(() => {
      this.selected.set(item);
    }, focused);
  }

  private turn(page: BudPage | null): void {
    this.change(
      () => {
        this.page.set(page);
      },
      page ? '.back' : undefined,
    );
  }

  /** Changes the content of the card, then its size. */
  private change(action: () => void, focused?: string): void {
    const from = this.surface()?.nativeElement.getBoundingClientRect();
    action();
    this.afterRender(() => {
      if (focused) {
        this.focus(focused);
      }
      if (from) {
        this.resize(from);
      }
    });
  }

  private closedSize(): Size {
    const { width, height } = this.trigger().nativeElement.getBoundingClientRect();
    return { width: width + 2 * GAP, height: height + 2 * GAP };
  }

  /** Changes the size of the card smoothly from the given one to the size of its content. */
  private resize(from: Size): void {
    const surface = this.surface()?.nativeElement;
    if (surface) {
      this.animation?.cancel();
      this.animate(surface, from, surface.getBoundingClientRect());
    }
  }

  private animate(surface: HTMLElement, from: Size, to: Size, done?: () => void): void {
    this.animation?.cancel();
    this.animation = undefined;
    // Zero when the user asked the system for less motion
    const duration = parseFloat(getComputedStyle(surface).getPropertyValue('--duration-normal')) * 1000;
    if (!duration) {
      done?.();
      return;
    }
    const frame = ({ width, height }: Size) => ({ width: `${String(width)}px`, height: `${String(height)}px` });
    this.animation = surface.animate([frame(from), frame(to)], {
      duration,
      easing: 'cubic-bezier(0.2, 0, 0, 1)',
      fill: done ? 'forwards' : 'none',
    });
    if (done) {
      this.animation.onfinish = done;
    }
  }

  private focus(selector: string): void {
    this.surface()?.nativeElement.querySelector<HTMLElement>(selector)?.focus();
  }

  private afterRender(action: () => void): void {
    afterNextRender(action, { injector: this.injector });
  }
}

interface Corner {
  readonly x: 'start' | 'end';
  readonly y: 'top' | 'bottom';
}

interface Size {
  readonly width: number;
  readonly height: number;
}
