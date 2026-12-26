import { moduleMetadata, type Meta, type StoryObj } from '@storybook/angular-vite';
import { Bud, BudItem } from '@vyat/ui';
import { expect, fn, screen, waitFor, within } from 'storybook/test';

import { allPermissions, EventRole, noPermissions } from '../../domain/roles';
import { EventRoles } from './event-roles';

const roles: readonly EventRole[] = [
  { id: 'creator', name: 'Создатель', kind: 'creator', permissions: allPermissions },
  {
    id: 'organizer',
    name: 'Организатор',
    kind: 'organizer',
    permissions: { ...allPermissions, canManageRoles: false },
  },
  { id: 'participant', name: 'Участник', kind: 'participant', permissions: noPermissions },
  { id: 'instructor', name: 'Инструктор', kind: 'custom', permissions: { ...noPermissions, canAddActors: true } },
  { id: 'long', name: 'Ответственный за снаряжение и питание всей группы', kind: 'custom', permissions: noPermissions },
];

const meta: Meta<EventRoles> = {
  title: 'Мероприятия/Роли и права',
  component: EventRoles,
  parameters: { docs: { story: { inline: false, height: '46rem' } } },
  decorators: [moduleMetadata({ imports: [Bud, BudItem] })],
  args: {
    roles,
    access: allPermissions,
    commands: {
      save: fn(() => Promise.resolve({ done: true, failure: null })),
      remove: fn(() => Promise.resolve({ done: true, failure: null })),
    },
  },
  // The heading and the button "Назад" of a role belong to the menu
  render: (args) => ({
    props: args,
    template: `
      <div style="min-height: 44rem">
        <vyat-bud icon="more" label="Действия мероприятия" heading="Действия">
          <vyat-bud-item icon="roles" label="Роли и права" [section]="section" />
        </vyat-bud>
      </div>
      <ng-template #section let-turn="turn">
        <app-event-roles [roles]="roles" [access]="access" [commands]="commands" [turn]="turn" />
      </ng-template>`,
  }),
};

export default meta;

type Story = StoryObj<EventRoles>;
type Play = NonNullable<Story['play']>;
type Context = Parameters<Play>[0];

const openSection = async ({ canvas, userEvent }: Context) => {
  await userEvent.click(canvas.getByRole('button', { name: 'Действия мероприятия' }));
  await userEvent.click(await screen.findByRole('button', { name: 'Роли и права' }));
  return within(await screen.findByRole('dialog', { name: 'Роли и права' }));
};
const openRole = async (context: Context, button: RegExp, heading: string) => {
  const list = await openSection(context);
  await context.userEvent.click(await list.findByRole('button', { name: button }));
  return within(await screen.findByRole('dialog', { name: heading }));
};

export const List: Story = {
  name: 'Список',
  play: async (context) => {
    const list = await openSection(context);

    await waitFor(() => expect(list.getByRole('button', { name: /Организатор\s*8 прав/ })).toBeVisible());
  },
};

export const Loading: Story = {
  name: 'Загрузка',
  args: { roles: [] },
  play: async (context) => {
    await openSection(context);
  },
};

export const Creator: Story = {
  name: 'Создатель',
  play: async (context) => {
    const card = await openRole(context, /Создатель/, 'Создатель');

    await waitFor(() => expect(card.getByText('У создателя всегда есть все права')).toBeVisible());
    for (const checkbox of card.getAllByRole('checkbox')) {
      await expect(checkbox).toBeDisabled();
    }
    await expect(card.queryByRole('textbox')).toBeNull();
    await expect(card.queryByRole('button', { name: 'Удалить роль' })).toBeNull();
  },
};

export const BuiltIn: Story = {
  name: 'Права участника',
  play: async (context) => {
    const { userEvent, args } = context;
    const card = await openRole(context, /Участник/, 'Участник');
    await expect(card.queryByRole('textbox')).toBeNull();
    await expect(card.queryByRole('button', { name: 'Сохранить' })).toBeNull();

    await userEvent.click(card.getByRole('checkbox', { name: 'Рассматривать заявки' }));
    await userEvent.click(await card.findByRole('button', { name: 'Сохранить' }));

    await expect(args.commands.save).toHaveBeenCalledWith(roles[2], {
      name: 'Участник',
      permissions: { ...noPermissions, canManageRegistrations: true },
    });
    // Back in the list, on the same role
    await screen.findByRole('dialog', { name: 'Роли и права' });
    await waitFor(() => expect(screen.getByRole('button', { name: /Участник/ })).toHaveFocus());
  },
};

export const New: Story = {
  name: 'Новая роль',
  play: async (context) => {
    const { userEvent, args } = context;
    const card = await openRole(context, /Создать роль/, 'Новая роль');

    await userEvent.click(card.getByRole('button', { name: 'Создать' }));
    await expect(await card.findByText('Введите название')).toBeInTheDocument();
    const name = card.getByRole('textbox', { name: 'Название' });
    await waitFor(() => expect(name).toHaveFocus());

    await userEvent.type(name, 'инструктор');
    await expect(await card.findByText('Такая роль уже есть')).toBeInTheDocument();
    await expect(args.commands.save).not.toHaveBeenCalled();

    await userEvent.clear(name);
    await userEvent.type(name, ' Медик ');
    await userEvent.click(card.getByRole('button', { name: 'Создать' }));

    await expect(args.commands.save).toHaveBeenCalledWith(null, { name: 'Медик', permissions: noPermissions });
  },
};

export const Refused: Story = {
  name: 'Сервер отказал',
  args: {
    commands: {
      save: () => Promise.resolve({ done: false, failure: 'Такая роль уже есть' }),
      remove: () => Promise.resolve({ done: false, failure: null }),
    },
  },
  play: async (context) => {
    const { userEvent } = context;
    const card = await openRole(context, /Инструктор/, 'Инструктор');
    await userEvent.type(card.getByRole('textbox', { name: 'Название' }), ' 2');
    await userEvent.click(await card.findByRole('button', { name: 'Сохранить' }));

    await waitFor(() => expect(card.getByRole('alert')).toHaveTextContent('Такая роль уже есть'));
    await expect(card.getByRole('textbox', { name: 'Название' })).toHaveValue('Инструктор 2');
  },
};

export const Discarded: Story = {
  name: 'Несохранённое пропадает',
  play: async (context) => {
    const { userEvent, args } = context;
    const card = await openRole(context, /Инструктор/, 'Инструктор');
    await userEvent.type(card.getByRole('textbox', { name: 'Название' }), ' 2');
    await card.findByRole('button', { name: 'Сохранить' });

    await userEvent.click(card.getByRole('button', { name: 'Назад' }));
    await userEvent.click(await screen.findByRole('button', { name: /Инструктор/ }));

    await expect(await screen.findByRole('textbox', { name: 'Название' })).toHaveValue('Инструктор');
    await expect(args.commands.save).not.toHaveBeenCalled();
  },
};

export const Deleting: Story = {
  name: 'Удаление',
  play: async (context) => {
    const { userEvent, args } = context;
    const card = await openRole(context, /Инструктор/, 'Инструктор');

    await userEvent.click(card.getByRole('button', { name: 'Удалить роль' }));

    await expect(args.commands.remove).toHaveBeenCalledWith(roles[3]);
    await screen.findByRole('dialog', { name: 'Роли и права' });
  },
};

export const BeyondOwnRights: Story = {
  name: 'Права, которых нет у пользователя',
  args: { access: { ...noPermissions, canEditInfo: true, canManageRoles: true } },
  play: async (context) => {
    const card = await openRole(context, /Инструктор/, 'Инструктор');

    await expect(card.getByRole('checkbox', { name: 'Редактировать информацию' })).toBeEnabled();
    await expect(card.getByRole('checkbox', { name: 'Добавлять' })).toBeDisabled();
    await waitFor(() => expect(card.getByText(/изменить их и удалить роль нельзя/)).toBeVisible());
    await expect(card.queryByRole('button', { name: 'Удалить роль' })).toBeNull();
  },
};
