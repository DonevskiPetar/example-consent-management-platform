import { TestBed } from '@angular/core/testing';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { ConsentBanner } from './consent-banner';
import { ConsentActions } from './consent.actions';
import { ConsentChoices } from './consent.models';
import { initialState } from './consent.reducer';

const allGranted: ConsentChoices = {
  necessary: true,
  preferences: true,
  statistics: true,
  marketing: true,
};

describe('ConsentBanner', () => {
  // SP-1431: the reported case, a visitor turning Marketing off and saving.
  it('saves Marketing as off after the visitor unticks it', async () => {
    TestBed.configureTestingModule({
      imports: [ConsentBanner],
      providers: [
        provideMockStore({
          initialState: {
            consent: {
              ...initialState,
              status: 'loaded',
              decision: { showBanner: true, reason: 'policy-changed', categories: allGranted },
            },
          },
        }),
      ],
    });
    const dispatch = vi.spyOn(TestBed.inject(MockStore), 'dispatch');
    const fixture = TestBed.createComponent(ConsentBanner);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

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
