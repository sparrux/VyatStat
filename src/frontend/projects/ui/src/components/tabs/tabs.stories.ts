import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect } from 'storybook/test';

import { Tab, Tabs } from './tabs';

const meta: Meta<Tabs> = {
  title: 'Составные компоненты/Вкладки',
  component: Tabs,
  decorators: [moduleMetadata({ imports: [Tab] })],
  args: { label: 'Заявки' },
  render: (args) => ({
    props: args,
    template: `
      <vyat-tabs style="max-width: 26rem" [label]="label" [(selected)]="selected">
        <vyat-tab key="pending" label="Ждут решения" [count]="3">Три заявки ждут решения.</vyat-tab>
        <vyat-tab key="history" label="История">Здесь решённые заявки.</vyat-tab>
      </vyat-tabs>`,
  }),
};

export default meta;

type Story = StoryObj<Tabs>;

export const Default: Story = { name: 'Обычные' };

export const Keyboard: Story = {
  name: 'Переключение с клавиатуры',
  play: async ({ canvas, userEvent }) => {
    canvas.getByRole('tab', { name: /Ждут решения/ }).focus();

    await userEvent.keyboard('{ArrowRight}');

    const history = canvas.getByRole('tab', { name: 'История' });
    await expect(history).toHaveFocus();
    await expect(history).toHaveAttribute('aria-selected', 'true');
    await expect(canvas.getByRole('tabpanel', { name: 'История' })).toHaveTextContent('Здесь решённые заявки.');
  },
};
