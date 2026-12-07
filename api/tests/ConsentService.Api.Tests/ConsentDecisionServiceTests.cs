using ConsentService.Api.Domain;
using ConsentService.Api.Services;
using ConsentService.Api.Tests.Fakes;

namespace ConsentService.Api.Tests;

public class ConsentDecisionServiceTests
{
    private const string Domain = InMemoryDomainConfigs.DomainId;

    private static ConsentRecord Record(string visitorId, string policyVersion = InMemoryDomainConfigs.PolicyVersion, bool marketing = true) => new()
    {
        DomainId = Domain,
        VisitorId = visitorId,
        PolicyVersion = policyVersion,
        RecordedAt = new DateTimeOffset(2026, 9, 1, 10, 0, 0, TimeSpan.Zero),
        Categories = new()
        {
            [ConsentCategory.Necessary] = true,
            [ConsentCategory.Preferences] = true,
            [ConsentCategory.Statistics] = true,
            [ConsentCategory.Marketing] = marketing,
        },
    };

    private static ConsentDecisionService CreateService(params ConsentRecord[] records) =>
        new(new InMemoryConsentStore(records), new InMemoryDomainConfigs());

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
