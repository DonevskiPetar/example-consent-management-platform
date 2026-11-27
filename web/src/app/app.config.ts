import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideEffects } from '@ngrx/effects';
import { provideStore } from '@ngrx/store';
import { consentFeature } from './consent/consent.reducer';
import * as consentEffects from './consent/consent.effects';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(),
    provideStore({ [consentFeature.name]: consentFeature.reducer }),
    provideEffects(consentEffects),
  ],
};
