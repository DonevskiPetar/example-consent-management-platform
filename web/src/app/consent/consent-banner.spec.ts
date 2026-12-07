import { TestBed } from '@angular/core/testing';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { ConsentBanner } from './consent-banner';
import { ConsentActions } from './consent.actions';
import { BannerReason, ConsentChoices } from './consent.models';
import { initialState } from './consent.reducer';

const allGranted: ConsentChoices = {
  necessary: true,
  preferences: true,
  statistics: true,
  marketing: true,
};

async function renderBanner(reason: BannerReason, categories: ConsentChoices = allGranted) {
  TestBed.configureTestingModule({
    imports: [ConsentBanner],
    providers: [
      provideMockStore({
        initialState: {
          consent: {
            ...initialState,
            status: 'loaded',
            decision: { showBanner: true, reason, categories },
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

    const marketing = [...element.querySelectorAll('label')].find((label) =>
      label.textContent?.includes('marketing'),
    )!;
    marketing.querySelector('input')!.click();
    [...element.querySelectorAll('button')]
      .find((button) => button.textContent?.includes('Save choices'))!
      .click();

    expect(dispatch).toHaveBeenCalledWith(
      ConsentActions.save({ categories: { ...allGranted, marketing: false } }),
    );
  });
});
