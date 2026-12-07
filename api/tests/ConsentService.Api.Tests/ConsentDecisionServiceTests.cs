using ConsentService.Api.Domain;
using ConsentService.Api.Services;
using ConsentService.Api.Tests.Fakes;

namespace ConsentService.Api.Tests;

public class ConsentDecisionServiceTests
{
    private const string Domain = InMemoryDomainConfigs.DomainId;

    // Every test runs at this fixed time, so expiry doesn't depend on when the tests run.
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static ConsentRecord Record(string visitorId, string policyVersion = InMemoryDomainConfigs.PolicyVersion, bool marketing = true) =>
        RecordFrom(visitorId, new DateTimeOffset(2026, 9, 1, 10, 0, 0, TimeSpan.Zero), policyVersion, marketing);

    private static ConsentRecord RecordFrom(
        string visitorId,
        DateTimeOffset? recordedAt,
        string policyVersion = InMemoryDomainConfigs.PolicyVersion,
        bool marketing = true)
    {
        return new ConsentRecord
        {
            DomainId = Domain,
            VisitorId = visitorId,
            PolicyVersion = policyVersion,
            RecordedAt = recordedAt,
            Categories = new()
            {
                [ConsentCategory.Necessary] = true,
                [ConsentCategory.Preferences] = true,
                [ConsentCategory.Statistics] = true,
                [ConsentCategory.Marketing] = marketing,
            },
        };
    }

    private static ConsentDecisionService CreateService(params ConsentRecord[] records) =>
        CreateService(new FakeClock(Now), records);

    private static ConsentDecisionService CreateService(FakeClock clock, params ConsentRecord[] records) =>
        new(new InMemoryConsentStore(records), new InMemoryDomainConfigs(), clock);

    [Fact]
    public async Task Unknown_domain_returns_null()
    {
        Assert.Null(await CreateService().DecideAsync("unknown-domain", "visitor"));
    }

    [Fact]
    public async Task Visitor_without_consent_sees_banner_and_only_necessary_is_allowed()
    {
        var decision = (await CreateService().DecideAsync(Domain, "new-visitor"))!;

        Assert.True(decision.ShowBanner);
        Assert.Equal(BannerReason.NoConsent, decision.Reason);
        Assert.True(decision.Categories[ConsentCategory.Necessary]);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Visitor_with_current_consent_does_not_see_banner()
    {
        var decision = (await CreateService(Record("visitor", marketing: false)).DecideAsync(Domain, "visitor"))!;

        Assert.False(decision.ShowBanner);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Visitor_is_asked_again_when_the_policy_changes()
    {
        var decision = (await CreateService(Record("visitor", policyVersion: "2024-10")).DecideAsync(Domain, "visitor"))!;

        Assert.True(decision.ShowBanner);
        Assert.Equal(BannerReason.PolicyChanged, decision.Reason);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    // SP-1423: consent is refreshed once it is 12 months old.
    [Fact]
    public async Task Consent_just_under_12_months_old_is_still_valid()
    {
        var service = CreateService(RecordFrom("visitor", Now.AddMonths(-12).AddSeconds(1)));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        Assert.False(decision.ShowBanner);
        Assert.Equal(BannerReason.None, decision.Reason);
        Assert.True(decision.Categories[ConsentCategory.Marketing]);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(36)]
    public async Task Consent_12_or_more_months_old_asks_again_and_allows_only_necessary(int monthsOld)
    {
        var service = CreateService(RecordFrom("visitor", Now.AddMonths(-monthsOld)));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        Assert.True(decision.ShowBanner);
        Assert.Equal(BannerReason.ConsentExpired, decision.Reason);
        Assert.True(decision.Categories[ConsentCategory.Necessary]);
        Assert.False(decision.Categories[ConsentCategory.Preferences]);
        Assert.False(decision.Categories[ConsentCategory.Statistics]);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Consent_given_on_29_February_expires_on_28_February_the_next_year()
    {
        var givenOnLeapDay = new DateTimeOffset(2028, 2, 29, 9, 0, 0, TimeSpan.Zero);
        var clock = new FakeClock(new DateTimeOffset(2029, 2, 27, 23, 59, 59, TimeSpan.Zero));
        var service = CreateService(clock, RecordFrom("visitor", givenOnLeapDay));

        Assert.False((await service.DecideAsync(Domain, "visitor"))!.ShowBanner);

        clock.UtcNow = new DateTimeOffset(2029, 2, 28, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(BannerReason.ConsentExpired, (await service.DecideAsync(Domain, "visitor"))!.Reason);
    }

    [Fact]
    public async Task Imported_consent_without_a_date_asks_again()
    {
        var service = CreateService(RecordFrom("visitor", recordedAt: null));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        Assert.True(decision.ShowBanner);
        Assert.Equal(BannerReason.ConsentExpired, decision.Reason);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task A_policy_change_is_reported_before_expiry()
    {
        var service = CreateService(RecordFrom("visitor", Now.AddMonths(-13), policyVersion: "2024-10"));

        Assert.Equal(BannerReason.PolicyChanged, (await service.DecideAsync(Domain, "visitor"))!.Reason);
    }

    [Fact]
    public async Task Choosing_again_after_expiry_hides_the_banner()
    {
        var service = CreateService(RecordFrom("visitor", Now.AddMonths(-13)));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        var decision = (await service.DecideAsync(Domain, "visitor"))!;
        Assert.False(decision.ShowBanner);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Saved_consent_expires_12_months_after_it_was_given()
    {
        var clock = new FakeClock(Now);
        var service = CreateService(clock);
        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        clock.UtcNow = Now.AddMonths(12).AddSeconds(-1);
        Assert.False((await service.DecideAsync(Domain, "visitor"))!.ShowBanner);

        clock.UtcNow = Now.AddMonths(12);
        Assert.Equal(BannerReason.ConsentExpired, (await service.DecideAsync(Domain, "visitor"))!.Reason);
    }

    [Fact]
    public async Task Saving_consent_stores_the_visitors_choice()
    {
        var service = CreateService();

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        var decision = (await service.DecideAsync(Domain, "visitor"))!;
        Assert.False(decision.ShowBanner);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
    }

    // Reproduces SP-1431.
    [Fact]
    public async Task Saving_without_a_category_withdraws_consent_for_it()
    {
        var service = CreateService(Record("visitor", marketing: true));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        Assert.False((await service.DecideAsync(Domain, "visitor"))!.Categories[ConsentCategory.Marketing]);
    }

    // SP-1431: the reported case, where the banner sends Marketing turned off.
    [Fact]
    public async Task Turning_a_category_off_withdraws_consent_for_it()
    {
        var service = CreateService(Record("visitor", marketing: true));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool>
        {
            [ConsentCategory.Necessary] = true,
            [ConsentCategory.Preferences] = true,
            [ConsentCategory.Statistics] = true,
            [ConsentCategory.Marketing] = false,
        });

        var decision = (await service.DecideAsync(Domain, "visitor"))!;
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
    }

    [Fact]
    public async Task Consent_can_be_granted_again_after_it_was_withdrawn()
    {
        var service = CreateService(Record("visitor", marketing: true));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Marketing] = false });
        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Marketing] = true });

        var decision = (await service.DecideAsync(Domain, "visitor"))!;
        Assert.True(decision.Categories[ConsentCategory.Marketing]);
        Assert.False(decision.Categories[ConsentCategory.Statistics]);
    }

    [Fact]
    public async Task Necessary_stays_allowed_even_if_a_save_refuses_it()
    {
        var service = CreateService();

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Necessary] = false });

        Assert.True((await service.DecideAsync(Domain, "visitor"))!.Categories[ConsentCategory.Necessary]);
    }
}
