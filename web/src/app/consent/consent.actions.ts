import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { ConsentChoices, ConsentDecision } from './consent.models';

export const ConsentActions = createActionGroup({
  source: 'Consent',
  events: {
    Load: emptyProps(),
    'Load Success': props<{ decision: ConsentDecision }>(),
    'Load Failure': props<{ error: string }>(),
    Save: props<{ categories: ConsentChoices }>(),
    'Save Success': props<{ categories: ConsentChoices }>(),
    'Save Failure': props<{ error: string }>(),
  },
});
