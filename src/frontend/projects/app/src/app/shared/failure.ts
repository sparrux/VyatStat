import { Component, input } from '@angular/core';

/** Why an action has failed, next to its button. Keep it on the page: a screen reader announces only changes. */
@Component({
  selector: 'app-failure',
  template: `
    @if (text(); as text) {
      <div class="failure">
        <div>
          <p>{{ text }}</p>
          @if (advice(); as advice) {
            <p>{{ advice }}</p>
          }
        </div>
      </div>
    }
  `,
  styleUrl: './failure.scss',
  host: { role: 'alert' },
})
export class Failure {
  readonly text = input.required<string | null>();
  readonly advice = input<string | null>(null);
}
