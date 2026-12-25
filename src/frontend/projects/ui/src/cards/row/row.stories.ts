import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';

import { Avatar } from '../../primitives/avatar/avatar';
import { Badge } from '../../primitives/badge/badge';
import { Row } from './row';

const meta: Meta<Row> = {
  title: 'Карточки/Строка списка',
  component: Row,
  decorators: [moduleMetadata({ imports: [Avatar, Badge] })],
  args: { heading: 'Ориентирование', details: '25–27 декабря, 12 участников', selected: false },
  render: (args) => ({
    props: args,
    template: `
      <button vyatRow type="button" style="max-width: 28rem" [heading]="heading" [details]="details" [selected]="selected">
        <vyat-avatar rowStart [name]="heading" />
        <vyat-badge rowEnd variant="raised" icon="calendar">Опубликовано</vyat-badge>
      </button>`,
  }),
};

export default meta;

type Story = StoryObj<Row>;

export const Clickable: Story = { name: 'Нажимается' };

export const Selected: Story = { name: 'Выбрана', args: { selected: true } };

export const LongName: Story = {
  name: 'Длинное название',
  args: { heading: 'Большой зимний выезд с ночёвкой в лесу и разбором снаряжения' },
};

export const Static: Story = {
  name: 'Не нажимается',
  render: () => ({
    template: `<div vyatRow heading="Север" details="Создатель"><vyat-avatar rowStart name="Север" /></div>`,
  }),
};
