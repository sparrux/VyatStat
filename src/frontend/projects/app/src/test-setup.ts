// jsdom has no layout: the elements have no size, so the observer has nothing to tell.
globalThis.ResizeObserver = class {
  observe(): void {
    // Nothing changes
  }
  unobserve(): void {
    // Nothing changes
  }
  disconnect(): void {
    // Nothing changes
  }
};

// Nothing is scrolled in jsdom, so the end of a list is never reached
globalThis.IntersectionObserver = class {
  readonly root = null;
  readonly rootMargin = '';
  readonly scrollMargin = '';
  readonly thresholds = [];
  observe(): void {
    // Nothing changes
  }
  unobserve(): void {
    // Nothing changes
  }
  disconnect(): void {
    // Nothing changes
  }
  takeRecords(): IntersectionObserverEntry[] {
    return [];
  }
};
