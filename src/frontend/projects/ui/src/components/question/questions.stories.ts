import { Component, inject, input, signal } from '@angular/core';
import type { Meta, StoryObj } from '@storybook/angular-vite';
import { expect, fireEvent, screen, waitFor } from 'storybook/test';

import { Button } from '../../primitives/button/button';
import { Question, Questions } from './questions';

@Component({
  selector: 'vyat-question-demo',
  imports: [Button],
  template: `
    <button vyatButton type="button" (click)="ask()">Спросить</button>
    <p>Ответ: {{ answer() ?? 'нет' }}</p>
  `,
})
class QuestionDemo {
  readonly question = input.required<Question<string>>();

  protected readonly answer = signal<string | undefined>(undefined);
  private readonly questions = inject(Questions);

  protected async ask(): Promise<void> {
    this.answer.set(await this.questions.ask(this.question()));
  }
}

const meta: Meta<QuestionDemo> = {
  title: 'Составные компоненты/Вопрос',
  component: QuestionDemo,
  args: {
    question: {
      title: 'Отменить мероприятие?',
      text: 'Участники увидят, что оно отменено. Вернуть его нельзя.',
      answers: [{ value: 'cancel', label: 'Отменить мероприятие' }],
      cancel: 'Не отменять',
    },
  },
};

export default meta;

type Story = StoryObj<QuestionDemo>;

export const Confirmation: Story = {
  name: 'Подтверждение',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Спросить' }));

    await waitFor(() => expect(screen.getByRole('alertdialog', { name: 'Отменить мероприятие?' })).toBeVisible());
    await waitFor(() => expect(screen.getByRole('button', { name: 'Не отменять' })).toHaveFocus());
  },
};

export const UnsavedChanges: Story = {
  name: 'Несохранённые изменения',
  args: {
    question: {
      title: 'Сохранить изменения?',
      answers: [
        { value: 'save', label: 'Сохранить' },
        { value: 'discard', label: 'Не сохранять' },
      ],
      cancel: 'Остаться',
    },
  },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('button', { name: 'Спросить' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Не сохранять' }));

    await expect(await canvas.findByText('Ответ: discard')).toBeVisible();
    await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull());

    await userEvent.click(canvas.getByRole('button', { name: 'Спросить' }));
    await screen.findByRole('alertdialog');
    // Angular CDK looks at `keyCode`, which `userEvent.keyboard` leaves empty
    await fireEvent.keyDown(document.activeElement ?? document.body, { key: 'Escape', keyCode: 27 });

    await expect(await canvas.findByText('Ответ: нет')).toBeVisible();
  },
};
