using ConsentService.Api.Common;
using ConsentService.Api.Data;
using ConsentService.Api.Domain;

namespace ConsentService.Api.Services;

/// <summary>Finds consent records we no longer need to keep. Run nightly by the ops job.</summary>
public sealed class RetentionService(IConsentStore consents, IClock clock)
{
    public const int RetentionMonths = 36;

    public Task<IReadOnlyList<ConsentRecord>> RecordsPastRetentionAsync(CancellationToken ct = default) =>
        consents.FindRecordedBeforeAsync(ConsentDates.AddCalendarMonths(clock.UtcNow, -RetentionMonths), ct);
}
