using System.Collections.Concurrent;
using ConsentService.Api.Data;
using ConsentService.Api.Domain;

namespace ConsentService.Api.Tests.Fakes;

public sealed class InMemoryConsentStore(IEnumerable<ConsentRecord>? seed = null) : IConsentStore
{
    private readonly ConcurrentDictionary<(string, string), ConsentRecord> _records =
        new((seed ?? []).ToDictionary(r => (r.DomainId, r.VisitorId)));

    public Task<ConsentRecord?> FindAsync(string domainId, string visitorId, CancellationToken ct = default) =>
        Task.FromResult(_records.GetValueOrDefault((domainId, visitorId)));

    public Task<IReadOnlyList<ConsentRecord>> FindRecordedBeforeAsync(DateTimeOffset cutoff, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ConsentRecord>>(_records.Values.Where(r => r.RecordedAt < cutoff).ToList());

    public Task UpsertAsync(ConsentRecord record, CancellationToken ct = default)
    {
        _records[(record.DomainId, record.VisitorId)] = record;
        return Task.CompletedTask;
    }
}
