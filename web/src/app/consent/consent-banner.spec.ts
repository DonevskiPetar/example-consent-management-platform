import { TestBed } from '@angular/core/testing';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { ConsentBanner } from './consent-banner';
import { ConsentActions } from './consent.actions';
import { BannerReason, ConsentChoices } from './consent.models';
import { ConsentState, initialState } from './consent.reducer';

const allGranted: ConsentChoices = {
  necessary: true,
  preferences: true,
  statistics: true,
  marketing: true,
};

async function renderBanner(
  reason: BannerReason,
  categories: ConsentChoices = allGranted,
  state: Partial<ConsentState> = {},
) {
  TestBed.configureTestingModule({
    imports: [ConsentBanner],
    providers: [
      provideMockStore({
        initialState: {
          consent: {
            ...initialState,
            status: 'loaded',
            decision: { showBanner: true, reason, categories },
            ...state,
          },
        },
      }),
    ],
  });
  const dispatch = vi.spyOn(TestBed.inject(MockStore), 'dispatch');
  const fixture = TestBed.createComponent(ConsentBanner);
  await fixture.whenStable();
  return { element: fixture.nativeElement as HTMLElement, dispatch };
}

describe('ConsentBanner', () => {
  // SP-1423: returning visitors are told why they're being asked again.
  it.each<[BannerReason, string]>([
    ['no-consent', 'We use cookies'],
    ['policy-changed', 'Our cookie policy has changed'],
    ['consent-expired', "It's been a while since you chose your cookie settings"],
  ])('explains a %s banner with "%s"', async (reason, heading) => {
    const { element } = await renderBanner(reason);

    expect(element.querySelector('h2')?.textContent?.trim()).toBe(heading);
  });

  // SP-1431: the reported case, a visitor turning Marketing off and saving.
  it('saves Marketing as off after the visitor unticks it', async () => {
    const { element, dispatch } = await renderBanner('policy-changed');

    element.querySelector<HTMLInputElement>('input[name="marketing"]')!.click();
    [...element.querySelectorAll('button')]
      .find((button) => button.textContent?.includes('Save choices'))!
      .click();

    expect(dispatch).toHaveBeenCalledWith(
      ConsentActions.save({ categories: { ...allGranted, marketing: false } }),
    );
  });

  // SP-1440: every category has a readable name, and Necessary can't be turned off.
  it('lists each category by name, with Necessary always on', async () => {
    const { element } = await renderBanner('no-consent');

    const names = [...element.querySelectorAll('.category .name')].map((name) =>
      name.firstChild?.textContent?.trim(),
    );
    const necessary = element.querySelector<HTMLInputElement>('input[name="necessary"]')!;

    expect(names).toEqual(['Necessary', 'Preferences', 'Statistics', 'Marketing']);
    expect(necessary.checked).toBe(true);
    expect(necessary.disabled).toBe(true);
  });

  it('saves only Statistics when the visitor picks it in the preferences', async () => {
    const noneGranted: ConsentChoices = {
      necessary: true,
      preferences: false,
      statistics: false,
      marketing: false,
    };
    const { element, dispatch } = await renderBanner('no-consent', noneGranted);

    element.querySelector<HTMLElement>('details.preferences summary')!.click();
    [...element.querySelectorAll('label')]
      .find((label) => label.textContent?.includes('Statistics'))!
      .click();
    [...element.querySelectorAll('button')]
      .find((button) => button.textContent?.includes('Save choices'))!
      .click();

    expect(dispatch).toHaveBeenLastCalledWith(
      ConsentActions.save({ categories: { ...noneGranted, statistics: true } }),
    );
  });

  it('tells the visitor when their choice could not be saved', async () => {
    const error = 'Could not save your choice. Please try again.';
    const { element } = await renderBanner('no-consent', allGranted, { error });

    expect(element.querySelector('[role="alert"]')?.textContent?.trim()).toBe(error);
  });

  it('shows that a save is in progress and blocks a second one', async () => {
    const { element } = await renderBanner('no-consent', allGranted, { saving: true });

    const buttons = [...element.querySelectorAll('button')];

    expect(element.querySelector('.banner')?.getAttribute('aria-busy')).toBe('true');
    expect(buttons.map((button) => button.textContent?.trim())).toContain('Saving…');
    expect(buttons.every((button) => button.disabled)).toBe(true);
  });

  // Refusing must be as easy as accepting: both sit on the first layer, outside the preferences.
  it('offers Reject all next to Accept all without opening the preferences', async () => {
    const { element } = await renderBanner('no-consent');

    const firstLayer = [...element.querySelectorAll('.actions button')].map((button) =>
      button.textContent?.trim(),
    );

    expect(firstLayer).toEqual(['Reject all', 'Accept all']);
    expect(element.querySelector('details.preferences')?.hasAttribute('open')).toBe(false);
  });
});
