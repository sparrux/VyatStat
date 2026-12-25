import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';

import { Button } from '../../primitives/button/button';
import { Notice } from './notice';

const meta: Meta<Notice> = {
  title: 'Составные компоненты/Сообщение о связи',
  component: Notice,
  decorators: [moduleMetadata({ imports: [Button] })],
  args: { open: true, text: 'Нет связи с сервером', icon: 'offline' },
  render: (args) => ({
    props: args,
    template: `
      <div style="min-height: 5rem">
        <vyat-notice [open]="open" [text]="text" [icon]="icon"><button vyatButton type="button" size="small">Повторить</button></vyat-notice>
      </div>`,
  }),
};

export default meta;

export const Default: StoryObj<Notice> = { name: 'Открыто' };
