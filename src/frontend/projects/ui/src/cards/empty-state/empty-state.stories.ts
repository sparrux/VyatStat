import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';

import { Button } from '../../primitives/button/button';
import { EmptyState } from './empty-state';

const meta: Meta<EmptyState> = {
  title: 'Карточки/Пустое состояние',
  component: EmptyState,
  decorators: [moduleMetadata({ imports: [Button] })],
  args: {
    icon: 'calendar',
    heading: 'Ближайших мероприятий нет',
    text: 'Здесь появится мероприятие, в котором вы участвуете.',
  },
};

export default meta;

type Story = StoryObj<EmptyState>;

export const Default: Story = { name: 'Только текст' };

export const WithAction: Story = {
  name: 'С действием',
  render: (args) => ({
    props: args,
    template: `<vyat-empty-state [icon]="icon" [heading]="heading" [text]="text"><button vyatButton type="button" variant="main">Создать мероприятие</button></vyat-empty-state>`,
  }),
};
