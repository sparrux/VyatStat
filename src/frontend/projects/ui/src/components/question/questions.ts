import { Dialog } from '@angular/cdk/dialog';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { nextId } from '../../utils/next-id';
import { QuestionData, QuestionDialog } from './question-dialog';

export interface Answer<T> {
  readonly value: T;
  readonly label: string;
}

export interface Question<T> {
  readonly title: string;
  /** What will happen after the answer. */
  readonly text?: string;
  /** The first answer is the main button. */
  readonly answers: readonly [Answer<T>, ...Answer<T>[]];
  /** The button that changes nothing; it gets the focus. */
  readonly cancel?: string;
}

/** Asks before an action that is hard to undo. */
@Injectable({ providedIn: 'root' })
export class Questions {
  private readonly dialog = inject(Dialog);

  /** The chosen answer or `undefined` if the user cancelled the question. */
  async ask<T>(question: Question<T>): Promise<T | undefined> {
    const id = nextId('question');
    const dialog = this.dialog.open<T, QuestionData>(QuestionDialog, {
      role: 'alertdialog',
      ariaLabelledBy: `${id}-title`,
      ariaDescribedBy: question.text ? `${id}-text` : null,
      autoFocus: '.cancel',
      backdropClass: 'vyat-backdrop',
      data: { ...question, id },
    });
    return firstValueFrom(dialog.closed, { defaultValue: undefined });
  }
}
