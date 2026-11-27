using ConsentService.Api.Domain;
using ConsentService.Api.Services;
using ConsentService.Api.Tests.Fakes;

namespace ConsentService.Api.Tests;

public class RetentionServiceTests
{
    private static ConsentRecord RecordedAt(string visitorId, DateTimeOffset? recordedAt) => new()
    {
        DomainId = InMemoryDomainConfigs.DomainId,
        VisitorId = visitorId,
        PolicyVersion = InMemoryDomainConfigs.PolicyVersion,
        RecordedAt = recordedAt,
        Categories = new() { [ConsentCategory.Necessary] = true },
    };

    [Fact]
    public async Task Finds_records_older_than_the_retention_period()
    {
        var store = new InMemoryConsentStore([
            RecordedAt("old", new DateTimeOffset(2023, 11, 1, 0, 0, 0, TimeSpan.Zero)),
            RecordedAt("recent", new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero)),
        ]);
        var clock = new FakeClock(new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));

        var due = await new RetentionService(store, clock).RecordsPastRetentionAsync();

        Assert.Equal("old", Assert.Single(due).VisitorId);
    }
}
