import { Component, inject } from '@angular/core';
import { Button, Notice } from '@vyat/ui';

import { Connection } from './connection';

/** One message for the whole site, shown until the API answers. */
@Component({
  selector: 'app-connection-notice',
  imports: [Button, Notice],
  template: `
    <vyat-notice text="Нет связи с сервером" [open]="connection.lost()">
      <button vyatButton type="button" size="small" [loading]="connection.checking()" (click)="connection.check()">
        Повторить
      </button>
    </vyat-notice>
  `,
})
export class ConnectionNotice {
  protected readonly connection = inject(Connection);
}
