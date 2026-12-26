import { computed, signal } from '@angular/core';

import { LoadedList } from '../domain/loaded-list';

const PAGE_SIZE = 20;

export interface PageRequest {
  readonly page: number;
  readonly pageSize: number;
}

/** `undefined` when the server has refused: then the list stays as it is. */
type ReadPage<T> = (request: PageRequest) => Promise<LoadedList<T> | undefined>;

interface Request<T> {
  readonly read: ReadPage<T>;
  readonly pages: number;
}

/** A long list that is loaded page by page. Only the answer to the last request is shown. */
export class PagedList<T extends { readonly id: string }> {
  private last: Request<T> | null = null;
  private readonly answer = signal<{ readonly request: Request<T>; readonly list: LoadedList<T> } | null>(null);

  /** `null` until the first page is loaded. */
  readonly loaded = computed(() => this.answer()?.list ?? null);

  /** Another list; the previous one stays until the answer comes. */
  start(read: ReadPage<T>): Promise<void> {
    return this.load({ read, pages: 1 });
  }

  /** Nothing is loaded any more; the answers that are still on their way are forgotten. */
  clear(): void {
    this.last = null;
    this.answer.set(null);
  }

  /** The same list with the same length, as it is on the server now. */
  async reload(): Promise<void> {
    if (this.last) {
      await this.load({ ...this.last });
    }
  }

  async loadMore(): Promise<void> {
    const answer = this.answer();
    if (answer?.request === this.last && answer.list.items.length < answer.list.total) {
      const { read, pages } = answer.request;
      await this.load({ read, pages: pages + 1 }, answer.list.items);
    }
  }

  /** `known` are the items of the pages before the last one; without them every page is read. */
  private async load(request: Request<T>, known?: readonly T[]): Promise<void> {
    this.last = request;
    const { read, pages } = request;
    const numbers = known ? [pages] : Array.from({ length: pages }, (_, index) => index + 1);
    const answers = await Promise.all(numbers.map((page) => read({ page, pageSize: PAGE_SIZE })));
    const total = answers.at(-1)?.total;
    if (this.last !== request || total === undefined) {
      return;
    }
    // The pages move when something is added to the list meanwhile, so an item may come twice
    const all = [...(known ?? []), ...answers.flatMap((answer) => answer?.items ?? [])];
    const items = [...new Map(all.map((item) => [item.id, item])).values()];
    const isWhole = pages * PAGE_SIZE >= total;
    this.answer.set({ request, list: { items, total: isWhole ? items.length : total } });
  }
}
