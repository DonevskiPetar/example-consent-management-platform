import { ConsentState, initialState } from './consent.reducer';
import { selectIsAllowed, selectShowBanner } from './consent.selectors';

const withDecision = (marketing: boolean): { consent: ConsentState } => ({
  consent: {
    ...initialState,
    status: 'loaded',
    decision: {
      showBanner: false,
      reason: 'none',
      categories: { necessary: true, preferences: false, statistics: true, marketing },
    },
  },
});

describe('consent selectors', () => {
  it('only allows necessary cookies before the decision has loaded', () => {
    const state = { consent: initialState };

    expect(selectIsAllowed('necessary')(state)).toBe(true);
    expect(selectIsAllowed('statistics')(state)).toBe(false);
    expect(selectShowBanner(state)).toBe(false);
  });

  it('follows the visitor’s choice once loaded', () => {
    expect(selectIsAllowed('marketing')(withDecision(true))).toBe(true);
    expect(selectIsAllowed('marketing')(withDecision(false))).toBe(false);
  });
});
