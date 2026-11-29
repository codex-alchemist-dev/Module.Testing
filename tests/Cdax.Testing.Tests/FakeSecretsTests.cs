using Cdax.Testing.Secrets;

namespace Cdax.Testing.Tests;

public sealed class FakeSecretsTests
{
    [Fact]
    public void EveryFakeValueIsNeutralAndNonEmpty()
    {
        foreach (var (name, value) in FakeSecrets.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(value), name);
            Assert.DoesNotContain("Bazaar", value, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void FakeValuesKeepTheirScannerPrefixes()
    {
        Assert.StartsWith("ghp_", FakeSecrets.GitHubPat, StringComparison.Ordinal);
        Assert.StartsWith("github_pat_", FakeSecrets.GitHubFineGrainedPat, StringComparison.Ordinal);
        Assert.StartsWith("AKIA", FakeSecrets.AwsAccessKeyId, StringComparison.Ordinal);
        Assert.StartsWith("sk-ant-api03-", FakeSecrets.AnthropicApiKey, StringComparison.Ordinal);
    }
}
