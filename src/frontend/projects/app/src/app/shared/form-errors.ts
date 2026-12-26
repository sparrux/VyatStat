import { FieldTree } from '@angular/forms/signals';

/** The error to show under a field: only after the user has left it or tried to send the form. */
export function shownError(field: FieldTree<string>): string | undefined {
  return field().touched() ? field().errors()[0]?.message : undefined;
}

/** For `onInvalid` of a form: moves the user to the first field with an error. */
export function focusFirstError(form: FieldTree<unknown>): void {
  form().errorSummary()[0]?.fieldTree().focusBoundControl();
}
