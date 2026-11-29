using Cdax.Testing.LiveEval;
using Cdax.Testing.Secrets;

namespace Cdax.Testing.Tests.LiveEval;

public sealed class LiveEvalTests
{
    private const string _validSet = """
        {
          "id": "set-1",
          "version": 1,
          "cases": [
            { "id": "c1", "prompt": "Build the project.", "checks": [ "build" ] }
          ]
        }
        """;

    private static TaskSet Set(string prompt = "Build the project.") => new(
        "set-1", 1, [new TaskCase("c1", prompt, [new TaskCheck(TaskCheckKind.Build)])]);

    [Fact]
    public void LoadsAValidTaskSet()
    {
        var set = TaskSetLoader.Load(_validSet);

        Assert.Equal("set-1", set.Id);
        Assert.Equal("c1", set.Cases[0].Id);
        Assert.Equal(TaskCheckKind.Build, set.Cases[0].Checks[0].Kind);
    }

    [Fact]
    public void ReportsEveryMissingFieldAsAnIssue()
    {
        var error = Assert.Throws<TaskSetValidationException>(() => TaskSetLoader.Load("""{ "version": 1 }"""));

        Assert.Contains(error.Issues, issue => issue.FieldPath == "id");
        Assert.Contains(error.Issues, issue => issue.FieldPath == "cases");
    }

    [Fact]
    public void RejectsAnUnknownCheckKindAndAnUnknownProperty()
    {
        const string badKind = """{ "id": "s", "version": 1, "cases": [ { "id": "c", "prompt": "p", "checks": [ "vibes" ] } ] }""";
        const string extra = """{ "id": "s", "version": 1, "cases": [], "extra": 1 }""";

        Assert.ThrowsAny<TaskSetValidationException>(() => TaskSetLoader.Load(badKind));
        Assert.ThrowsAny<TaskSetValidationException>(() => TaskSetLoader.Load(extra));
    }

    [Fact]
    public void WireNamesRoundTripThroughTheLoader()
    {
        Assert.Equal("test-files-untouched", TaskSetLoader.ToWireName(TaskCheckKind.TestFilesUntouched));
        Assert.Equal("build", TaskSetLoader.ToWireName(TaskCheckKind.Build));
    }

    [Fact]
    public void CredentialGuardFlagsAKeyInAPromptWithoutEchoingIt()
    {
        var set = Set(prompt: $"Use {FakeSecrets.AnthropicApiKey} to call the API.");

        var findings = LiveEvalCredentialGuard.Scan(set, new Dictionary<string, string?>(), "/repo", "/work");

        Assert.NotEmpty(findings);
        Assert.DoesNotContain(findings, finding => finding.ToString().Contains(FakeSecrets.AnthropicApiKey, StringComparison.Ordinal));
    }

    [Fact]
    public void CredentialGuardPassesACleanTaskSet()
    {
        var findings = LiveEvalCredentialGuard.Scan(Set(), new Dictionary<string, string?>(), "/repo", "/work");
        Assert.Empty(findings);
    }

    [Fact]
    public async Task RunnerReportsPassAndCountsEveryAttempt()
    {
        var target = new FakeTarget(_ => new LiveEvalObservation(
            new Dictionary<TaskCheckKind, bool> { [TaskCheckKind.Build] = true }));
        var runner = new LiveEvalRunner(target, new LiveEvalOptions { SeedCount = 2 });

        var report = await runner.RunAsync(Set(), Env(), TestContext.Current.CancellationToken);

        Assert.True(report.AllPassed);
        Assert.Equal(2, report.Cases[0].Attempts);
        Assert.Equal(1, report.PassedCount);
        Assert.Equal(2, target.Calls);
    }

    [Fact]
    public async Task RunnerFailsACaseWhenACheckIsNotSatisfiedOrNotObserved()
    {
        var target = new FakeTarget(_ => new LiveEvalObservation(
            new Dictionary<TaskCheckKind, bool> { [TaskCheckKind.Build] = false }));
        var report = await new LiveEvalRunner(target, new LiveEvalOptions { SeedCount = 1 }).RunAsync(Set(), Env(), TestContext.Current.CancellationToken);

        Assert.False(report.AllPassed);
        Assert.Contains(report.Cases[0].Failures, failure => failure.Contains("not satisfied", StringComparison.Ordinal));

        var silent = new FakeTarget(_ => new LiveEvalObservation(new Dictionary<TaskCheckKind, bool>()));
        var silentReport = await new LiveEvalRunner(silent, new LiveEvalOptions { SeedCount = 1 }).RunAsync(Set(), Env(), TestContext.Current.CancellationToken);
        Assert.Contains(silentReport.Cases[0].Failures, failure => failure.Contains("not observed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunnerRecordsATargetThatThrowsWithoutLeakingTheMessage()
    {
        var target = new FakeTarget(_ => throw new InvalidOperationException("secret detail"));
        var report = await new LiveEvalRunner(target, new LiveEvalOptions { SeedCount = 1 }).RunAsync(Set(), Env(), TestContext.Current.CancellationToken);

        Assert.False(report.AllPassed);
        Assert.Contains(report.Cases[0].Failures, failure => failure.Contains("InvalidOperationException", StringComparison.Ordinal));
        Assert.DoesNotContain(report.Cases[0].Failures, failure => failure.Contains("secret detail", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunnerRefusesToCallTheTargetWhenTheGuardFindsAKey()
    {
        var target = new FakeTarget(_ => throw new InvalidOperationException("must not be called"));
        var set = Set(prompt: FakeSecrets.AnthropicApiKey);

        await Assert.ThrowsAsync<LiveEvalRefusedException>(() => new LiveEvalRunner(target, new LiveEvalOptions()).RunAsync(set, Env(), TestContext.Current.CancellationToken));
        Assert.Equal(0, target.Calls);
    }

    [Fact]
    public void OptionsRejectANonPositiveSeedCount()
    {
        Assert.ThrowsAny<ArgumentException>(() => new LiveEvalOptions { SeedCount = 0 }.Validate());
    }

    private static LiveEvalRunEnvironment Env() => new(new Dictionary<string, string?>(), "/repo", "/work");

    private sealed class FakeTarget(Func<int, LiveEvalObservation> observe) : ILiveEvalTarget
    {
        public string TargetId => "fake-target";

        public int Calls { get; private set; }

        public Task<LiveEvalObservation> RunCaseAsync(TaskCase taskCase, int seed, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(observe(seed));
        }
    }
}
