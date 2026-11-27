import { Component, inject } from '@angular/core';
import { Store } from '@ngrx/store';
import { ConsentBanner } from './consent/consent-banner';
import { ConsentActions } from './consent/consent.actions';
import { selectIsAllowed, selectStatus } from './consent/consent.selectors';

@Component({
  selector: 'app-root',
  imports: [ConsentBanner],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly store = inject(Store);

  protected readonly status = this.store.selectSignal(selectStatus);
  protected readonly scripts = [
    { name: 'Session cookie', allowed: this.store.selectSignal(selectIsAllowed('necessary')) },
    { name: 'Saved language', allowed: this.store.selectSignal(selectIsAllowed('preferences')) },
    { name: 'Analytics', allowed: this.store.selectSignal(selectIsAllowed('statistics')) },
    { name: 'Ad pixel', allowed: this.store.selectSignal(selectIsAllowed('marketing')) },
  ];

  constructor() {
    this.store.dispatch(ConsentActions.load());
  }
}
