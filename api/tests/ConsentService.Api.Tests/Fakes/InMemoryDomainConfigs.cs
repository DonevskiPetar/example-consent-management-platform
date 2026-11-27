using ConsentService.Api.Data;
using ConsentService.Api.Domain;

namespace ConsentService.Api.Tests.Fakes;

public sealed class InMemoryDomainConfigs : IDomainConfigs
{
    public const string DomainId = "demo-shop";
    public const string PolicyVersion = "2025-04";

    public Task<DomainConfig?> FindAsync(string domainId, CancellationToken ct = default) =>
        Task.FromResult(domainId == DomainId ? new DomainConfig(DomainId, "Demo Shop", PolicyVersion) : null);
}
