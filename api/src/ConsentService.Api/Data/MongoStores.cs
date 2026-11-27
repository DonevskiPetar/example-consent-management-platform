using ConsentService.Api.Domain;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace ConsentService.Api.Data;

public sealed class MongoConsentStore(IMongoDatabase database) : IConsentStore
{
    private readonly IMongoCollection<ConsentDocument> _consents = database.GetCollection<ConsentDocument>("consents");

    public async Task<ConsentRecord?> FindAsync(string domainId, string visitorId, CancellationToken ct = default)
    {
        var id = ConsentDocument.IdFor(domainId, visitorId);
        var document = await _consents.Find(d => d.Id == id).FirstOrDefaultAsync(ct);
        return document?.ToRecord();
    }

    public async Task<IReadOnlyList<ConsentRecord>> FindRecordedBeforeAsync(DateTimeOffset cutoff, CancellationToken ct = default)
    {
        var filter = Builders<ConsentDocument>.Filter.Lt(d => d.RecordedAt, cutoff.UtcDateTime);
        var documents = await _consents.Find(filter).ToListAsync(ct);
        return documents.Select(d => d.ToRecord()).ToList();
    }

    public Task UpsertAsync(ConsentRecord record, CancellationToken ct = default)
    {
        var document = ConsentDocument.From(record);
        return _consents.ReplaceOneAsync(d => d.Id == document.Id, document, new ReplaceOptions { IsUpsert = true }, ct);
    }
}

public sealed class MongoDomainConfigs(IMongoDatabase database) : IDomainConfigs
{
    private readonly IMongoCollection<DomainDocument> _domains = database.GetCollection<DomainDocument>("domains");

    public async Task<DomainConfig?> FindAsync(string domainId, CancellationToken ct = default)
    {
        var document = await _domains.Find(d => d.Id == domainId).FirstOrDefaultAsync(ct);
        return document is null ? null : new DomainConfig(document.Id, document.DisplayName, document.PolicyVersion);
    }
}

internal sealed class ConsentDocument
{
    [BsonId]
    public string Id { get; set; } = "";
    public string DomainId { get; set; } = "";
    public string VisitorId { get; set; } = "";
    public Dictionary<string, bool> Categories { get; set; } = [];
    public string PolicyVersion { get; set; } = "";

    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? RecordedAt { get; set; }

    public string Source { get; set; } = "banner";

    public static string IdFor(string domainId, string visitorId) => $"{domainId}:{visitorId}";

    public static ConsentDocument From(ConsentRecord record) => new()
    {
        Id = IdFor(record.DomainId, record.VisitorId),
        DomainId = record.DomainId,
        VisitorId = record.VisitorId,
        Categories = record.Categories.ToDictionary(c => c.Key.ToString().ToLowerInvariant(), c => c.Value),
        PolicyVersion = record.PolicyVersion,
        RecordedAt = record.RecordedAt?.UtcDateTime,
        Source = record.Source,
    };

    public ConsentRecord ToRecord() => new()
    {
        DomainId = DomainId,
        VisitorId = VisitorId,
        Categories = Categories.ToDictionary(c => Enum.Parse<ConsentCategory>(c.Key, ignoreCase: true), c => c.Value),
        PolicyVersion = PolicyVersion,
        RecordedAt = RecordedAt is { } recordedAt ? new DateTimeOffset(recordedAt, TimeSpan.Zero) : null,
        Source = Source,
    };
}

internal sealed class DomainDocument
{
    [BsonId]
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PolicyVersion { get; set; } = "";
}
