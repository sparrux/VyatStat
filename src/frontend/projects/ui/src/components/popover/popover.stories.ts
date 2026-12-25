import { Component, inject, viewChild } from '@angular/core';
import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect, screen, waitFor } from 'storybook/test';

import { Button } from '../../primitives/button/button';
import { Checkbox } from '../../primitives/checkbox/checkbox';
import { TextInput } from '../../primitives/text-input/text-input';
import { Questions } from '../question/questions';
import { Popover } from './popover';

@Component({
  selector: 'vyat-popover-question-demo',
  imports: [Button, Popover],
  template: `
    <button vyatButton type="button" [vyatPopover]="card" heading="Мероприятие">Действия</button>
    <ng-template #card><button vyatButton type="button" (click)="leave()">Покинуть</button></ng-template>
  `,
})
class PopoverQuestionDemo {
  private readonly questions = inject(Questions);
  private readonly popover = viewChild.required(Popover);

  protected async leave(): Promise<void> {
    const answer = await this.questions.ask({
      title: 'Покинуть мероприятие?',
      answers: [{ value: 'leave', label: 'Да, покинуть' }],
    });
    if (answer) {
      this.popover().close();
    }
  }
}

const meta: Meta<Popover> = {
  title: 'Составные компоненты/Всплывающая карточка',
  component: Popover,
  decorators: [moduleMetadata({ imports: [Button, Checkbox, PopoverQuestionDemo, TextInput] })],
  args: { heading: 'Роли участника' },
  render: ({ heading }) => ({
    props: { heading },
    template: `
      <div style="display: flex; justify-content: center; min-height: 22rem">
        <button vyatButton type="button" [vyatPopover]="card" [heading]="heading">Изменить роли</button>
        <ng-template #card let-close="close">
          <vyat-checkbox [checked]="true">Организатор</vyat-checkbox>
          <vyat-checkbox>Повар</vyat-checkbox>
          <vyat-checkbox>Инструктор</vyat-checkbox>
          <button vyatButton type="button" variant="main" style="margin-top: var(--space-4)" (click)="close()">Сохранить</button>
        </ng-template>
      </div>`,
  }),
};

export default meta;

type Story = StoryObj<Popover>;

export const Opened: Story = {
  name: 'Открыта',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Изменить роли' }));

    // The card appears smoothly: in its first frame it is still transparent
    await waitFor(() => expect(screen.getByRole('dialog', { name: 'Роли участника' })).toBeVisible());
  },
};

export const Closing: Story = {
  name: 'Закрытие',
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: 'Изменить роли' });
    const closed = async () => {
      await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
      await expect(button).toHaveAttribute('aria-expanded', 'false');
      await waitFor(() => expect(button).toHaveFocus());
    };

    await userEvent.click(button);
    await waitFor(() => expect(screen.getByRole('button', { name: 'Закрыть' })).toHaveFocus());
    await userEvent.keyboard('{Escape}');
    await closed();

    await userEvent.click(button);
    await userEvent.click(await screen.findByRole('button', { name: 'Сохранить' }));
    await closed();
  },
};

export const ClickOutside: Story = {
  name: 'Клик мимо',
  render: ({ heading }) => ({
    props: { heading },
    template: `
      <button vyatButton type="button" [vyatPopover]="card" [heading]="heading">Изменить роли</button>
      <ng-template #card>Содержимое</ng-template>
      <input vyatInput aria-label="Соседнее поле" style="margin-top: 14rem" />
      <p>Просто текст</p>`,
  }),
  play: async ({ canvas, userEvent }) => {
    const button = canvas.getByRole('button', { name: 'Изменить роли' });
    const field = canvas.getByRole('textbox', { name: 'Соседнее поле' });
    const open = async () => {
      await userEvent.click(button);
      await waitFor(() => expect(screen.getByRole('button', { name: 'Закрыть' })).toHaveFocus());
    };

    // The focus stays where the user has clicked
    await open();
    await userEvent.click(field);
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    await expect(field).toHaveFocus();

    // Nothing has taken the focus, so it returns to the button
    await open();
    await userEvent.click(canvas.getByText('Просто текст'));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    await expect(button).toHaveFocus();
  },
};

export const QuestionOver: Story = {
  name: 'Вопрос поверх карточки',
  render: () => ({ template: '<vyat-popover-question-demo />' }),
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Действия' }));

    await userEvent.click(await screen.findByRole('button', { name: 'Покинуть' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Отмена' }));
    await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull());
    await waitFor(() => expect(screen.getByRole('dialog', { name: 'Мероприятие' })).toBeVisible());

    await userEvent.click(screen.getByRole('button', { name: 'Покинуть' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Да, покинуть' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  },
};
