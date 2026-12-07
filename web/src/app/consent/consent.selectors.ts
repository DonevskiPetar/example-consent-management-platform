import { createSelector } from '@ngrx/store';
import { consentFeature } from './consent.reducer';
import { ConsentCategory } from './consent.models';

export const { selectDecision, selectStatus, selectSaving, selectError } = consentFeature;

export const selectShowBanner = createSelector(selectDecision, (decision) => decision?.showBanner ?? false);

export const selectBannerReason = createSelector(selectDecision, (decision) => decision?.reason ?? null);

// Until we know the visitor's choice, nothing except necessary cookies may load.
export const selectIsAllowed = (category: ConsentCategory) =>
  createSelector(selectDecision, (decision) =>
    category === 'necessary' ? true : (decision?.categories[category] ?? false),
  );
