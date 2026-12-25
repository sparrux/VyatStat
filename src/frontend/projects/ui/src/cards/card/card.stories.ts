import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';

import { Avatar } from '../../primitives/avatar/avatar';
import { Button } from '../../primitives/button/button';
import { Icon } from '../../primitives/icon/icon';
import { Row } from '../row/row';
import { Card } from './card';

const meta: Meta<Card> = {
  title: 'Карточки/Карточка',
  component: Card,
  decorators: [moduleMetadata({ imports: [Avatar, Button, Icon, Row] })],
  args: { heading: 'Описание' },
  render: (args) => ({
    props: args,
    template: `<section vyatCard style="max-width: 26rem" [heading]="heading">Учимся работать с картой и компасом на местности.</section>`,
  }),
};

export default meta;

type Story = StoryObj<Card>;

export const Default: Story = { name: 'С заголовком' };

export const Plain: Story = { name: 'Без заголовка', args: { heading: undefined } };

export const Members: Story = {
  name: 'Со списком и действием',
  render: () => ({
    props: {
      members: [
        ['Север', 'Создатель'],
        ['Лиса', 'Организатор, Повар'],
        ['Тихий', 'Участник'],
      ],
    },
    template: `
      <section vyatCard heading="Участники" style="max-width: 22rem">
        <button cardAction vyatButton type="button" round size="small" aria-label="Добавить участника"><vyat-icon name="plus" /></button>
        @for (member of members; track member[0]) {
          <div vyatRow [heading]="member[0]" [details]="member[1]">
            <vyat-avatar rowStart size="small" [name]="member[0]" />
            <button rowEnd vyatButton type="button" round size="small" variant="quiet" [attr.aria-label]="'Изменить: ' + member[0]"><vyat-icon name="edit" /></button>
          </div>
        }
      </section>`,
  }),
};
