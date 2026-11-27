import { createFeature, createReducer, on } from '@ngrx/store';
import { ConsentActions } from './consent.actions';
import { ConsentDecision } from './consent.models';

export interface ConsentState {
  decision: ConsentDecision | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
  saving: boolean;
  error: string | null;
}

export const initialState: ConsentState = {
  decision: null,
  status: 'idle',
  saving: false,
  error: null,
};

export const consentFeature = createFeature({
  name: 'consent',
  reducer: createReducer(
    initialState,
    on(ConsentActions.load, (state): ConsentState => ({ ...state, status: 'loading', error: null })),
    on(ConsentActions.loadSuccess, (state, { decision }): ConsentState => ({ ...state, decision, status: 'loaded' })),
    on(ConsentActions.loadFailure, (state, { error }): ConsentState => ({ ...state, status: 'error', error })),
    on(ConsentActions.save, (state): ConsentState => ({ ...state, saving: true, error: null })),
    on(ConsentActions.saveSuccess, (state, { categories }): ConsentState => ({
      ...state,
      saving: false,
      decision: { showBanner: false, reason: 'none', categories: { ...categories, necessary: true } },
    })),
    on(ConsentActions.saveFailure, (state, { error }): ConsentState => ({ ...state, saving: false, error })),
  ),
});
