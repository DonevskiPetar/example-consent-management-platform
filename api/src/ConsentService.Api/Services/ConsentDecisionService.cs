using ConsentService.Api.Data;
using ConsentService.Api.Domain;

namespace ConsentService.Api.Services;

public sealed class ConsentDecisionService(IConsentStore consents, IDomainConfigs domains)
{
    /// <summary>Works out whether to show the banner and which categories are allowed. Null if the domain is unknown.</summary>
    public async Task<ConsentDecision?> DecideAsync(string domainId, string visitorId, CancellationToken ct = default)
    {
        var domain = await domains.FindAsync(domainId, ct);
        if (domain is null)
        {
            return null;
        }

        var record = await consents.FindAsync(domainId, visitorId, ct);
        if (record is null)
        {
            return ConsentDecision.NecessaryOnly(BannerReason.NoConsent);
        }

        if (record.PolicyVersion != domain.PolicyVersion)
        {
            return ConsentDecision.NecessaryOnly(BannerReason.PolicyChanged);
        }

        var categories = new Dictionary<ConsentCategory, bool>(record.Categories)
        {
            [ConsentCategory.Necessary] = true,
        };
        return new ConsentDecision(false, BannerReason.None, categories);
    }

    /// <summary>Stores the visitor's choice. Returns false if the domain is unknown.</summary>
    public async Task<bool> SaveAsync(
        string domainId,
        string visitorId,
        IReadOnlyDictionary<ConsentCategory, bool> choices,
        CancellationToken ct = default)
    {
        var domain = await domains.FindAsync(domainId, ct);
        if (domain is null)
        {
            return false;
        }

        // Merge with what we already have so a partial update doesn't wipe the visitor's other choices.
        var existing = await consents.FindAsync(domainId, visitorId, ct);
        var categories = existing is null
            ? new Dictionary<ConsentCategory, bool>()
            : new Dictionary<ConsentCategory, bool>(existing.Categories);

        foreach (var (category, granted) in choices)
        {
            categories[category] = granted;
        }

        categories[ConsentCategory.Necessary] = true;

        await consents.UpsertAsync(new ConsentRecord
        {
            DomainId = domainId,
            VisitorId = visitorId,
            Categories = categories,
            PolicyVersion = domain.PolicyVersion,
            RecordedAt = DateTimeOffset.UtcNow,
        }, ct);
        return true;
    }
}
