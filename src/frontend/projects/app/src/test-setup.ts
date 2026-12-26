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
