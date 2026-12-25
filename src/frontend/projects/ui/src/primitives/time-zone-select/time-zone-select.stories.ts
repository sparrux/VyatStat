import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { expect, fn, screen, waitFor } from 'storybook/test';

import { Field } from '../field/field';
import { TimeZoneSelect } from './time-zone-select';

const meta: Meta<TimeZoneSelect> = {
  title: 'Основные элементы/Часовой пояс',
  component: TimeZoneSelect,
  decorators: [moduleMetadata({ imports: [Field] })],
  args: { value: 'Europe/Moscow', disabled: false, at: new Date('2027-01-10T12:00Z'), valueChange: fn() },
  render: (args) => ({
    props: args,
    template: `
      <vyat-field label="Часовой пояс" style="max-width: 22rem">
        <vyat-time-zone-select [value]="value" [disabled]="disabled" [at]="at" (valueChange)="valueChange($event)" />
      </vyat-field>`,
  }),
};

export default meta;

type Story = StoryObj<TimeZoneSelect>;

export const Default: Story = { name: 'Обычный' };

export const Searching: Story = {
  name: 'Поиск',
  play: async ({ canvas, userEvent, args }) => {
    await userEvent.click(canvas.getByRole('combobox', { name: 'Часовой пояс' }));
    const search = await screen.findByRole('combobox', { name: 'Поиск в списке' });

    await userEvent.type(search, 'екат');
    await expect(screen.getAllByRole('option')).toHaveLength(1);
    await userEvent.keyboard('{Enter}');

    await expect(args.valueChange).toHaveBeenCalledWith('Asia/Yekaterinburg');
    await expect(canvas.getByRole('combobox')).toHaveTextContent('ЕкатеринбургUTC+5');
  },
};

export const NothingFound: Story = {
  name: 'Ничего не найдено',
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByRole('combobox'));

    await userEvent.type(await screen.findByRole('combobox', { name: 'Поиск в списке' }), 'Нарния');

    await waitFor(() => expect(screen.getByText('Ничего не найдено')).toBeVisible());
  },
};
