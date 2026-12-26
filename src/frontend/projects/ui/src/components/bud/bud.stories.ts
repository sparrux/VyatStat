import { Component, inject, signal } from '@angular/core';
import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect, fn, screen, waitFor } from 'storybook/test';

import { Button } from '../../primitives/button/button';
import { Field } from '../../primitives/field/field';
import { TextInput } from '../../primitives/text-input/text-input';
import { Row } from '../../cards/row/row';
import { Questions } from '../question/questions';
import { Tab, Tabs } from '../tabs/tabs';
import { Bud, BudContext, BudItem } from './bud';

const userBud = `
  <vyat-bud label="Меню пользователя" heading="Север" details="sever">
    <vyat-bud-item icon="user" label="Профиль" [section]="profile" />
    <vyat-bud-item icon="theme" label="Тёмная тема" keepOpen (chosen)="chosen('theme')" />
    <vyat-bud-item icon="exit" label="Выйти" separated (chosen)="chosen('exit')" />
  </vyat-bud>
  <ng-template #profile>
    <div style="display: grid; gap: var(--space-3)">
      <vyat-field label="Логин" disabledReason="Логин изменить нельзя">
        <input vyatInput value="sever" disabled />
      </vyat-field>
      <vyat-field label="Никнейм"><input vyatInput value="Север" /></vyat-field>
      <button vyatButton type="button">Сменить пароль</button>
    </div>
  </ng-template>`;

const eventBud = `
  <vyat-bud icon="more" label="Действия с мероприятием" heading="Действия">
    <vyat-bud-item icon="edit" label="Редактировать" (chosen)="chosen('edit')" />
    <vyat-bud-item icon="requests" label="Заявки" [attention]="requests" [section]="applications" />
    <vyat-bud-item icon="roles" label="Роли и права" [section]="roles" />
    <vyat-bud-item icon="lock" label="Закрыть регистрацию" (chosen)="chosen('close')" />
    <vyat-bud-item icon="close" label="Отменить" separated (chosen)="chosen('cancel')" />
    <vyat-bud-item icon="trash" label="Удалить" (chosen)="chosen('delete')" />
  </vyat-bud>
  <ng-template #applications>
    <vyat-tabs label="Заявки">
      <vyat-tab key="pending" label="Ждут решения" [count]="requests">
        <div vyatRow heading="Лиса" details="Сегодня, 12:40"></div>
        <div vyatRow heading="Тихий" details="Вчера, 18:05"></div>
      </vyat-tab>
      <vyat-tab key="history" label="История">Пока пусто</vyat-tab>
    </vyat-tabs>
  </ng-template>
  <ng-template #roles let-back="back">
    <div vyatRow heading="Организатор" details="Все права"></div>
    <div vyatRow heading="Участник" details="Просмотр"></div>
    <button vyatButton type="button" (click)="back()">Готово</button>
  </ng-template>`;

@Component({
  selector: 'vyat-bud-question-demo',
  imports: [Bud, BudItem],
  template: `
    <vyat-bud icon="more" label="Действия с мероприятием" heading="Действия">
      <vyat-bud-item icon="trash" label="Удалить" (chosen)="remove()" />
    </vyat-bud>
  `,
})
class BudQuestionDemo {
  private readonly questions = inject(Questions);

  protected remove(): void {
    void this.questions.ask({ title: 'Удалить мероприятие?', answers: [{ value: true, label: 'Да, удалить' }] });
  }
}

const place = (style: string, content: string) =>
  `<div style="display: flex; min-height: 30rem; ${style}">${content}</div>`;

const meta: Meta<Bud> = {
  title: 'Составные компоненты/Бутон',
  component: Bud,
  // The card opens over the page, so on the page of the documentation every story needs a page of its own
  parameters: { docs: { story: { inline: false, height: '32rem' } } },
  decorators: [moduleMetadata({ imports: [BudItem, BudQuestionDemo, Button, Field, Row, Tab, Tabs, TextInput] })],
};

export default meta;

type Story = StoryObj<Bud>;

export const User: Story = {
  name: 'Кнопка пользователя',
  render: () => ({ props: { chosen: fn() }, template: place('justify-content: end', userBud) }),
};

export const UserOnPhone: Story = {
  name: 'Кнопка пользователя на телефоне',
  render: () => ({
    props: { chosen: fn() },
    template: `<div style="position: fixed; bottom: 1rem; left: 1rem">${userBud}</div>`,
  }),
};

export const EventMenu: Story = {
  name: 'Меню мероприятия',
  render: () => ({
    props: { chosen: fn(), requests: 3 },
    template: place('justify-content: end', eventBud),
  }),
};

const opened = async (name: string) => {
  // The card appears smoothly: in its first frame the content is still transparent
  await waitFor(() => expect(screen.getByRole('dialog', { name })).toBeVisible());
};
const closed = async () => {
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
};

export const Opened: Story = {
  ...User,
  name: 'Открыта',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Меню пользователя' }));

    await opened('Меню пользователя');
    await waitFor(() => expect(screen.getByRole('button', { name: 'Профиль' })).toHaveFocus());
  },
};

export const OpenedUpwards: Story = {
  ...UserOnPhone,
  name: 'Открыта вверх',
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: 'Меню пользователя' });
    const { left, top } = button.getBoundingClientRect();

    await userEvent.click(button);
    await opened('Меню пользователя');

    // The face of the button does not move
    await waitFor(async () => {
      const face = screen.getByRole('button', { name: 'Закрыть' }).getBoundingClientRect();
      await expect(face.left).toBeCloseTo(left, 0);
      await expect(face.top).toBeCloseTo(top, 0);
    });
    await expect(screen.getByRole('button', { name: 'Профиль' }).getBoundingClientRect().top).toBeLessThan(top);
  },
};

export const InTheMiddle: Story = {
  name: 'Посередине узкого экрана',
  globals: { viewport: { value: 'mobile1' } },
  render: () => ({
    props: { chosen: fn(), requests: 0 },
    template: `<div style="position: fixed; top: 1rem; left: calc(50% - 1rem)">${eventBud}</div>`,
  }),
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: 'Действия с мероприятием' });
    const { left, top } = button.getBoundingClientRect();
    // The usual width of the card does not fit on either side
    await expect(document.documentElement.clientWidth).toBeLessThan(500);

    await userEvent.click(button);
    await opened('Действия с мероприятием');

    // The card becomes narrower instead of moving together with the face of the button
    await waitFor(async () => {
      const face = screen.getByRole('button', { name: 'Закрыть' }).getBoundingClientRect();
      await expect(face.left).toBeCloseTo(left, 0);
      await expect(face.top).toBeCloseTo(top, 0);
    });
    await expect(screen.getByRole('dialog').getBoundingClientRect().left).toBeGreaterThanOrEqual(0);
  },
};

export const Hover: Story = {
  ...User,
  name: 'Наведение',
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: 'Меню пользователя' });

    // Opens and closes with the pointer and does not touch the focus
    await userEvent.hover(button);
    await opened('Меню пользователя');
    await expect(document.body).toHaveFocus();
    await userEvent.unhover(button);
    await closed();
    await expect(document.body).toHaveFocus();

    // The first click keeps the card, the second one closes it
    await userEvent.hover(button);
    await opened('Меню пользователя');
    await userEvent.click(screen.getByRole('button', { name: 'Закрыть' }));
    await waitFor(() => expect(screen.getByRole('button', { name: 'Профиль' })).toHaveFocus());
    await userEvent.click(screen.getByRole('button', { name: 'Закрыть' }));
    await closed();
  },
};

export const Section: Story = {
  ...EventMenu,
  name: 'Раздел',
  play: async ({ canvas, userEvent }) => {
    // The closed button tells what needs attention
    await userEvent.click(canvas.getByRole('button', { name: 'Действия с мероприятием. Заявки: 3' }));
    await userEvent.click(await screen.findByRole('button', { name: /^Заявки/ }));

    await opened('Заявки');
    await waitFor(() => expect(screen.getByRole('button', { name: 'Назад' })).toHaveFocus());
    await waitFor(() => expect(screen.getByRole('tab', { name: /Ждут решения/ })).toBeVisible());

    await userEvent.click(screen.getByRole('button', { name: 'Назад' }));
    await waitFor(() => expect(screen.getByRole('button', { name: /^Заявки/ })).toHaveFocus());
  },
};

@Component({
  selector: 'vyat-bud-pages-demo',
  imports: [Bud, BudItem, Button],
  template: `
    <vyat-bud icon="more" label="Действия с мероприятием" heading="Действия">
      <vyat-bud-item icon="edit" label="Редактировать" />
      @if (allowed()) {
        <vyat-bud-item icon="roles" label="Роли и права" [section]="roles" />
      }
    </vyat-bud>
    <ng-template #roles let-turn="turn">
      @if (opened()) {
        <button vyatButton type="button" (click)="allowed.set(false)">Потерять право</button>
      } @else {
        <button vyatButton type="button" (click)="open(turn)">Организатор</button>
      }
    </ng-template>
  `,
})
class BudPagesDemo {
  protected readonly opened = signal(false);
  protected readonly allowed = signal(true);

  protected open(turn: BudContext['turn']): void {
    turn({
      heading: 'Организатор',
      closed: () => {
        this.opened.set(false);
      },
    });
    this.opened.set(true);
  }
}

const pages: Story = {
  render: () => ({
    moduleMetadata: { imports: [BudPagesDemo] },
    template: place('justify-content: end', '<vyat-bud-pages-demo />'),
  }),
};

export const PageInSection: Story = {
  ...pages,
  name: 'Страница внутри раздела',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Действия с мероприятием' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Роли и права' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Организатор' }));

    await opened('Организатор');
    await waitFor(() => expect(screen.getByRole('button', { name: 'Назад' })).toHaveFocus());

    // One step at a time: the section, then the list
    await userEvent.click(screen.getByRole('button', { name: 'Назад' }));
    await opened('Роли и права');
    await waitFor(() => expect(screen.getByRole('button', { name: 'Организатор' })).toBeVisible());
    await userEvent.click(screen.getByRole('button', { name: 'Назад' }));
    await waitFor(() => expect(screen.getByRole('button', { name: 'Роли и права' })).toHaveFocus());
  },
};

export const LostSection: Story = {
  ...pages,
  name: 'Открытый раздел пропал',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Действия с мероприятием' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Роли и права' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Организатор' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Потерять право' }));

    await opened('Действия с мероприятием');
    await waitFor(() => expect(screen.getByRole('button', { name: 'Редактировать' })).toHaveFocus());
  },
};

export const Closing: Story = {
  ...User,
  name: 'Закрытие',
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: 'Меню пользователя' });

    await userEvent.click(button);
    await userEvent.click(await screen.findByRole('button', { name: 'Тёмная тема' }));
    await expect(button).toHaveAttribute('aria-expanded', 'true');
    await userEvent.keyboard('{Escape}');
    await closed();
    await expect(button).toHaveAttribute('aria-expanded', 'false');
    await expect(button).toHaveFocus();

    await userEvent.click(button);
    await userEvent.click(await screen.findByRole('button', { name: 'Выйти' }));
    await closed();

    await userEvent.click(button);
    await opened('Меню пользователя');
    await userEvent.click(document.body);
    await closed();
  },
};

export const QuestionAfter: Story = {
  name: 'Вопрос после действия',
  render: () => ({ template: place('justify-content: end', '<vyat-bud-question-demo />') }),
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: 'Действия с мероприятием' });

    await userEvent.click(button);
    await userEvent.click(await screen.findByRole('button', { name: 'Удалить' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Отмена' }));

    await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull());
    await waitFor(() => expect(button).toHaveFocus());
  },
};

export const MarkAfterClosing: Story = {
  ...EventMenu,
  name: 'Значок после закрытия',
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: /^Действия с мероприятием/ });
    const isMarkHidden = () => button.classList.contains('covered');

    await userEvent.hover(button);
    await opened('Действия с мероприятием');
    await waitFor(() => expect(isMarkHidden()).toBe(true));

    // The mark waits until the card is gone, otherwise it is seen behind the closing card
    const shownUnderCard: boolean[] = [];
    const observer = new MutationObserver(() => {
      shownUnderCard.push(!isMarkHidden() && !!document.querySelector('[role="dialog"]'));
    });
    observer.observe(document.body, { subtree: true, childList: true, attributes: true });
    await userEvent.unhover(button);
    await waitFor(() => expect(isMarkHidden()).toBe(false));
    observer.disconnect();

    await expect(shownUnderCard).not.toContain(true);
    await waitFor(() => expect(getComputedStyle(button.querySelector('.mark') ?? button).opacity).toBe('1'));
  },
};
