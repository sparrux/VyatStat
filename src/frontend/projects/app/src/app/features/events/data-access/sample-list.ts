import { computed, Signal, signal } from '@angular/core';

import { LoadedList } from '../domain/loaded-list';

const PAGE_SIZE = 20;

/** Gives a long list of the sample data page by page until the pages are connected to the API (#68). */
export class SampleList<T> {
  private readonly pages = signal(1);
  private loading = false;

  /** `null` until the first page is loaded. */
  readonly loaded = computed<LoadedList<T> | null>(() => {
    const all = this.all();
    return all && { items: all.slice(0, this.pages() * PAGE_SIZE), total: all.length };
  });

  constructor(
    private readonly all: Signal<readonly T[] | null>,
    private readonly answer: () => Promise<void>,
  ) {}

  /** Starts again from the first page. */
  reset(): void {
    this.pages.set(1);
  }

  async loadMore(): Promise<void> {
    const loaded = this.loaded();
    if (this.loading || !loaded || loaded.items.length === loaded.total) {
      return;
    }
    const pages = this.pages();
    this.loading = true;
    await this.answer();
    this.loading = false;
    // Another list may have been started meanwhile
    this.pages.update((current) => (current === pages ? pages + 1 : current));
  }
}
