import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Component, inject } from '@angular/core';

import { Button } from '../../primitives/button/button';
import type { Question } from './questions';

export type QuestionData = Question<unknown> & { readonly id: string };

/** The dialog opened by `Questions`; it is not used on its own. */
@Component({
  selector: 'vyat-question-dialog',
  imports: [Button],
  template: `
    <h2 [id]="question.id + '-title'">{{ question.title }}</h2>
    @if (question.text; as text) {
      <p [id]="question.id + '-text'">{{ text }}</p>
    }
    <div class="answers">
      @for (answer of question.answers; track answer.value) {
        <button vyatButton type="button" [variant]="$first ? 'main' : 'default'" (click)="dialog.close(answer.value)">
          {{ answer.label }}
        </button>
      }
      <button vyatButton type="button" class="cancel" (click)="dialog.close()">
        {{ question.cancel ?? 'Отмена' }}
      </button>
    </div>
  `,
  styleUrl: './question-dialog.scss',
})
export class QuestionDialog {
  protected readonly question = inject<QuestionData>(DIALOG_DATA);
  protected readonly dialog = inject(DialogRef);
}
