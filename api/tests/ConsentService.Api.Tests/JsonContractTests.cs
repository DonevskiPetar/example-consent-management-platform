using System.Text.Json;
using ConsentService.Api.Domain;

namespace ConsentService.Api.Tests;

/// <summary>
/// The web app matches on these exact strings (see BannerReason in consent.models.ts), so a
/// renamed enum value must fail here rather than silently break the banner.
/// </summary>
public class JsonContractTests
{
    private static readonly JsonSerializerOptions Options = JsonDefaults.Configure(new JsonSerializerOptions());

    [Theory]
    [InlineData(BannerReason.None, "none")]
    [InlineData(BannerReason.NoConsent, "no-consent")]
    [InlineData(BannerReason.PolicyChanged, "policy-changed")]
    [InlineData(BannerReason.ConsentExpired, "consent-expired")]
    public void Banner_reasons_are_sent_as_the_values_the_web_app_expects(BannerReason reason, string expected)
    {
        Assert.Equal($"\"{expected}\"", JsonSerializer.Serialize(reason, Options));
    }

    [Fact]
    public void Every_banner_reason_has_a_contract_test()
    {
        // Fails when a reason is added without a matching InlineData above (and a heading in the web app).
        Assert.Equal(4, Enum.GetValues<BannerReason>().Length);
    }
}
