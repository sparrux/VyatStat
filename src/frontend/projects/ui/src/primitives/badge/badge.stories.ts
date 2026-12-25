import type { Meta, StoryObj } from '@storybook/angular-vite';

import { Badge } from './badge';

const meta: Meta<Badge> = {
  title: 'Основные элементы/Метка',
  component: Badge,
  args: { variant: 'raised', icon: 'calendar', struck: false },
  argTypes: { variant: { control: 'radio', options: ['plain', 'dashed', 'raised', 'filled', 'pressed'] } },
  render: (args) => ({
    props: args,
    template: `<vyat-badge [variant]="variant" [icon]="icon" [struck]="struck">Опубликовано</vyat-badge>`,
  }),
};

export default meta;

type Story = StoryObj<Badge>;

export const Default: Story = { name: 'Одна' };

export const Statuses: Story = {
  name: 'Статусы мероприятия',
  render: () => ({
    template: `
      <div style="display: flex; flex-wrap: wrap; gap: var(--space-3)">
        <vyat-badge variant="dashed" icon="edit">Черновик</vyat-badge>
        <vyat-badge variant="raised" icon="calendar">Опубликовано</vyat-badge>
        <vyat-badge variant="filled" icon="play">Проводится</vyat-badge>
        <vyat-badge variant="pressed" icon="check">Завершено</vyat-badge>
        <vyat-badge variant="pressed" icon="close" struck>Отменено</vyat-badge>
        <vyat-badge icon="lock">Закрытое</vyat-badge>
        <vyat-badge>Регистрация закрыта</vyat-badge>
      </div>`,
  }),
};
