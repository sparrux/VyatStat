import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import {
  afterRenderEffect,
  booleanAttribute,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';

import { nextId } from '../../utils/next-id';
import { Option } from '../../utils/option';
import { Field } from '../field/field';
import { Icon } from '../icon/icon';
import { TextInput } from '../text-input/text-input';

const normalize = (text: string) => text.toLowerCase().replaceAll('ё', 'е').replaceAll('_', ' ').trim();

/** One value out of a list. A long list gets a search with `searchable`. */
@Component({
  selector: 'vyat-select',
  imports: [CdkConnectedOverlay, CdkOverlayOrigin, Icon, TextInput],
  templateUrl: './select.html',
  styleUrl: './select.scss',
  // The button is the control of the field; the search inside the list must not take its id and error
  viewProviders: [{ provide: Field, useValue: null }],
})
export class Select<T> {
  readonly options = input.required<readonly Option<T>[]>();
  readonly value = model<T>();
  readonly placeholder = input('Выберите');
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly searchable = input(false, { transform: booleanAttribute });
  /** The name of the control when it is not inside `Field`. */
  readonly label = input<string>();
  readonly touch = output();

  protected readonly field = inject(Field, { optional: true, skipSelf: true });
  protected readonly id = this.field?.controlId ?? nextId('select');
  protected readonly listId = nextId('list');
  protected readonly open = signal(false);
  protected readonly query = signal('');
  protected readonly active = signal(0);
  protected readonly width = signal(0);
  protected readonly positions: ConnectedPosition[] = [
    { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 8 },
    { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -8 },
  ];

  protected readonly selected = computed(() => this.options().find(({ value }) => value === this.value()));
  protected readonly visible = computed(() => {
    const words = normalize(this.query()).split(/\s+/);
    return this.options().filter(({ label, description = '', keywords = '' }) => {
      const text = normalize(`${label} ${description} ${keywords}`);
      return words.every((word) => text.includes(word));
    });
  });
  protected readonly activeId = computed(() =>
    this.open() && this.visible().length > 0 ? this.optionId(this.active()) : null,
  );

  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly search = viewChild<TextInput>('search');
  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  constructor() {
    afterRenderEffect(() => this.search()?.element.focus());
    afterRenderEffect(() => {
      this.list()?.nativeElement.children.item(this.active())?.scrollIntoView({ block: 'nearest' });
    });
  }

  protected optionId(index: number): string {
    return `${this.listId}-${String(index)}`;
  }

  protected show(): void {
    this.query.set('');
    this.active.set(
      Math.max(
        0,
        this.options().findIndex(({ value }) => value === this.value()),
      ),
    );
    this.width.set(this.trigger().nativeElement.offsetWidth);
    this.open.set(true);
  }

  protected close(): void {
    if (!this.open()) {
      return;
    }
    this.open.set(false);
    this.touch.emit();
  }

  protected choose(option: Option<T> | undefined): void {
    if (!option) {
      return;
    }
    this.value.set(option.value);
    this.closeAndFocus();
  }

  protected find(query: string): void {
    this.query.set(query);
    this.active.set(0);
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (!this.open()) {
      // Enter and Space open the list as a click on the button
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
        event.preventDefault();
        this.show();
      }
      return;
    }

    const last = this.visible().length - 1;
    switch (event.key) {
      case 'ArrowDown':
        this.active.update((index) => Math.min(index + 1, last));
        break;
      case 'ArrowUp':
        this.active.update((index) => Math.max(index - 1, 0));
        break;
      case 'Home':
        this.active.set(0);
        break;
      case 'End':
        this.active.set(last);
        break;
      case 'Enter':
        this.choose(this.visible()[this.active()]);
        break;
      case ' ':
        // In the search a space is a part of the text
        if (this.searchable()) {
          return;
        }
        this.choose(this.visible()[this.active()]);
        break;
      case 'Tab':
        // The focus moves on from the control, not from the list at the end of the page
        this.closeAndFocus();
        return;
      default:
        return;
    }
    event.preventDefault();
  }

  /** The overlay closed by itself: Escape or its origin has left the screen. */
  protected onDetach(): void {
    if (this.open()) {
      this.closeAndFocus();
    }
  }

  private closeAndFocus(): void {
    this.trigger().nativeElement.focus();
    this.close();
  }
}
