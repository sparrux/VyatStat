/** One choice of a control that offers several of them. */
export interface Option<T> {
  readonly value: T;
  readonly label: string;
  /** A short addition next to the label, for example the offset of a time zone. */
  readonly description?: string;
  /** Extra words the option is found by in a searchable list. */
  readonly keywords?: string;
}
