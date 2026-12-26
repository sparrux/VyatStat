import { PagedList, PageRequest } from './paged-list';

interface Item {
  readonly id: string;
}

const itemsOf = (count: number, prefix = 'item') =>
  Array.from({ length: count }, (_, index): Item => ({ id: `${prefix}-${String(index)}` }));

describe('PagedList', () => {
  let server: Item[];
  let pages: number[];
  let list: PagedList<Item>;

  const read = ({ page, pageSize }: PageRequest) => {
    pages.push(page);
    return Promise.resolve({ items: server.slice((page - 1) * pageSize, page * pageSize), total: server.length });
  };
  const size = () => list.loaded()?.items.length;

  beforeEach(async () => {
    server = itemsOf(45);
    pages = [];
    list = new PagedList();
    expect(list.loaded()).toBeNull();
    await list.start(read);
  });

  it('is loaded page by page until its end', async () => {
    expect(size()).toBe(20);
    expect(list.loaded()?.total).toBe(45);

    await list.loadMore();
    await list.loadMore();
    await list.loadMore();

    expect(list.loaded()?.items).toEqual(server);
    expect(pages).toEqual([1, 2, 3]);
  });

  it('does not ask for a page twice', async () => {
    await Promise.all([list.loadMore(), list.loadMore()]);

    expect(pages).toEqual([1, 2]);
  });

  it('has an item once when the pages have moved, and still ends', async () => {
    server.unshift({ id: 'new' });

    await list.loadMore();
    await list.loadMore();

    expect(size()).toBe(45);
    expect(list.loaded()?.total).toBe(45);
  });

  it('keeps its length when it is read again', async () => {
    await list.loadMore();
    server.unshift({ id: 'new' });

    await list.reload();

    expect(size()).toBe(40);
    expect(list.loaded()?.items[0].id).toBe('new');
  });

  it('becomes shorter when its end is gone', async () => {
    await list.loadMore();
    server = itemsOf(5);

    await list.reload();

    expect(list.loaded()).toEqual({ items: server, total: 5 });
  });

  it('forgets a late answer for another list', async () => {
    let answerLate: () => void = () => undefined;
    const late = list.start(
      () =>
        new Promise((resolve) => {
          answerLate = () => {
            resolve({ items: itemsOf(1, 'late'), total: 1 });
          };
        }),
    );
    server = itemsOf(3, 'last');
    await list.start(read);

    answerLate();
    await late;

    expect(list.loaded()?.items).toEqual(server);
  });

  it('forgets everything when it is cleared, also the answer on its way', async () => {
    const more = list.loadMore();
    list.clear();
    await more;

    expect(list.loaded()).toBeNull();
    await list.reload();
    expect(pages).toEqual([1, 2]);
  });

  it('stays as it is after a refusal', async () => {
    await list.start(() => Promise.resolve(undefined));

    expect(size()).toBe(20);
  });
});
