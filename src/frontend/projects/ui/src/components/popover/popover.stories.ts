import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect, screen, waitFor } from 'storybook/test';

import { Button } from '../../primitives/button/button';
import { Checkbox } from '../../primitives/checkbox/checkbox';
import { Popover } from './popover';

const meta: Meta<Popover> = {
  title: 'Составные компоненты/Всплывающая карточка',
  component: Popover,
  decorators: [moduleMetadata({ imports: [Button, Checkbox] })],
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

    await expect(await screen.findByRole('dialog', { name: 'Роли участника' })).toBeVisible();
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
