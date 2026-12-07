import { Actions } from '@ngrx/effects';
import { firstValueFrom, of } from 'rxjs';
import { ConsentActions } from './consent.actions';
import { ConsentApiService } from './consent-api.service';
import { saveConsent } from './consent.effects';
import { ConsentChoices } from './consent.models';

describe('saveConsent effect', () => {
  // SP-1431: categories the visitor turned off must reach the API, or the old choice is kept.
  it('sends categories that were turned off', async () => {
    const save = vi.fn(() => of(undefined));
    const api = { save } as unknown as ConsentApiService;
    const categories: ConsentChoices = {
      necessary: true,
      preferences: true,
      statistics: false,
      marketing: false,
    };
    const actions$ = new Actions(of(ConsentActions.save({ categories })));

    const result = await firstValueFrom(saveConsent(actions$, api));

    expect(save).toHaveBeenCalledWith(categories);
    expect(result).toEqual(ConsentActions.saveSuccess({ categories }));
  });
});
