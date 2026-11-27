import { ConsentActions } from './consent.actions';
import { ConsentDecision } from './consent.models';
import { consentFeature, initialState } from './consent.reducer';

const reducer = consentFeature.reducer;

const decision: ConsentDecision = {
  showBanner: true,
  reason: 'no-consent',
  categories: { necessary: true, preferences: false, statistics: false, marketing: false },
};

describe('consent reducer', () => {
  it('stores the decision when it loads', () => {
    const state = reducer(initialState, ConsentActions.loadSuccess({ decision }));

    expect(state.status).toBe('loaded');
    expect(state.decision).toEqual(decision);
  });

  it('hides the banner once the visitor has saved', () => {
    const loaded = reducer(initialState, ConsentActions.loadSuccess({ decision }));
    const categories = { necessary: true, preferences: false, statistics: true, marketing: false };

    const state = reducer(loaded, ConsentActions.saveSuccess({ categories }));

    expect(state.decision?.showBanner).toBe(false);
    expect(state.decision?.categories.statistics).toBe(true);
    expect(state.saving).toBe(false);
  });
});
