using ConsentService.Api.Common;
using ConsentService.Api.Data;
using ConsentService.Api.Domain;

namespace ConsentService.Api.Services;

public sealed class ConsentDecisionService(IConsentStore consents, IDomainConfigs domains, IClock clock)
{
    /// <summary>How long consent lasts before the visitor is asked again.</summary>
    public const int ConsentValidityMonths = 12;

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

        if (HasExpired(record))
        {
            return ConsentDecision.NecessaryOnly(BannerReason.ConsentExpired);
        }

        var categories = new Dictionary<ConsentCategory, bool>(record.Categories)
        {
            [ConsentCategory.Necessary] = true,
        };
        return new ConsentDecision(false, BannerReason.None, categories);
    }

    /// <summary>
    /// Stores the visitor's choice, replacing any earlier one. Categories missing from
    /// <paramref name="choices"/> are stored as not granted, so a visitor can withdraw consent.
    /// Returns false if the domain is unknown.
    /// </summary>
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

        // Each save is the visitor's complete answer: anything they didn't grant is withdrawn.
        // Necessary cookies can't be refused.
        var categories = Enum.GetValues<ConsentCategory>().ToDictionary(
            category => category,
            category => category == ConsentCategory.Necessary || choices.GetValueOrDefault(category));

        await consents.UpsertAsync(new ConsentRecord
        {
            DomainId = domainId,
            VisitorId = visitorId,
            Categories = categories,
            PolicyVersion = domain.PolicyVersion,
            RecordedAt = clock.UtcNow,
        }, ct);
        return true;
    }

    /// <summary>
    /// Consent expires on the anniversary of when it was given. Records imported from v1 have
    /// no date, so we can't show they are recent: they count as expired.
    /// </summary>
    private bool HasExpired(ConsentRecord record) =>
        record.RecordedAt is not { } recordedAt
        || ConsentDates.HasElapsed(recordedAt, ConsentValidityMonths, clock.UtcNow);
}
