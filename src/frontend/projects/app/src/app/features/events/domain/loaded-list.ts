/** The part of a long list that is already loaded. */
export interface LoadedList<T> {
  readonly items: readonly T[];
  /** The size of the whole list. */
  readonly total: number;
}
