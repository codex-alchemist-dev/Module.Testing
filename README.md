# Module.Testing (Cdax.Testing)

A shared test kit for .NET projects: deterministic seeds and ids, a controllable clock, neutral fake secrets, replay
fixtures and a live-eval harness. Namespace and package: `Cdax.Testing`. Licence: AGPL-3.0-only.

The library has **no package dependencies**. It is pure logic: no providers, no database, no network, no UI. Providers
for a particular stack (a database container, a UI headless harness) belong in the consuming project.

## Targets

- `net10.0`: current LTS. Required in CI.
- `net11.0`: current stable. Required in CI.
- `net12.0`: next preview. Advisory in CI (it runs when a preview SDK is available).

Supported on the same terms as the owner's day-zero rule: the current LTS, the current stable release, and the current
preview, so a preview becoming stable needs no porting work.

## Install

    dotnet add package Cdax.Testing

Until the package is published to a feed, reference the project directly:

    <ProjectReference Include="path/to/Module.Testing/src/Cdax.Testing/Cdax.Testing.csproj" />

## Usage

### Seeds and deterministic ids

A seed is pinned by the `CDAX_TEST_SEED` environment variable, or chosen at random. A failing run logs the seed so it
can be replayed.

```csharp
using Cdax.Testing;

var seed = TestSeed.FromEnvironment();
var ids = new DeterministicIds(seed);

string id = ids.NextId("order");       // "order_" + 32 hex digits, the same on every run for this seed
int pick = ids.NextInt(10);            // 0..9, unbiased
```

`SeededRun` wraps a test body and logs the seed (and clock, if given) when it throws:

```csharp
SeededRun.Execute(seed, s =>
{
    var ids = new DeterministicIds(s);
    // ... assertions that depend on ids
}, clock);
```

### A controllable clock

`FakeClock` is a `TimeProvider`. Timers fire only when a test advances time, in due-time order:

```csharp
var clock = new FakeClock(); // starts at FakeClock.DefaultStart (2026-01-01T00:00:00Z)
var fired = 0;
using var timer = clock.CreateTimer(_ => fired++, null, TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);

clock.Advance(TimeSpan.FromSeconds(10));
// fired == 1
```

Pass the clock wherever your code takes a `TimeProvider`.

### Fake secrets

`FakeSecrets` holds obviously fake, scanner-shaped credentials. Use them instead of inventing literals:

```csharp
var prompt = $"Use {FakeSecrets.AnthropicApiKey} to call the API.";
```

Every value is assembled from pieces, so no complete secret-shaped literal sits in your source.

### Replay fixtures

Transcript fixtures are JSON with `format`, `name` and `records`. The comparator checks structure only: record kind,
order and the structural keys each kind names. Ids, timestamps and text are ignored.

```csharp
using Cdax.Testing.Replay;

var expected = ReplayFixtureLoader.Load("fixtures/expected.json");
var actual = ReplayFixtureLoader.Parse(json, "actual");

ReplayComparison result = ReplayComparator.Compare(expected, actual);
if (!result.Matches)
{
    Console.WriteLine($"{result.Mismatch!.Reason} at {result.Mismatch.Index}: {result.Mismatch.Detail}");
}
```

Record kinds (`ReplayKind`) and their structural keys:

| Kind | Wire name | Structural key |
|---|---|---|
| `Message` | `message` | `speaker` |
| `ToolCall` | `tool_call` | `tool` |
| `ModelRequest` | `model_request` | `model` |
| `ModelResponse` | `model_response` | `model` |
| `Trigger` | `trigger` | `actor` |

The loader rejects unknown properties, out-of-order sequence numbers, and text that looks like an email address or a
key. `ReplaySanitizer.EnsureClean` applies the same checks to a parsed document.

### Live-eval harness

A live eval runs a task set against a target. The credential guard runs first; a finding stops the run before any
target call.

```csharp
using Cdax.Testing.LiveEval;

var set = TaskSetLoader.Load(json);
var runner = new LiveEvalRunner(myTarget, new LiveEvalOptions { SeedCount = 3 });
LiveEvalReport report = await runner.RunAsync(set, new LiveEvalRunEnvironment(env, repoRoot, workDir));
```

`myTarget` implements `ILiveEvalTarget`. It must not depend on the host application.

Task sets are JSON with `id`, `version` and `cases`. Each case has `id`, `prompt` and `checks`, where a check is a
string such as `build`, `tests` or `must-flag`. Unknown properties are errors.

## Layout

- `src/Cdax.Testing`: the library.
- `tests/Cdax.Testing.Tests`: xUnit v3 tests, in-memory fakes only.
- `samples/Cdax.Testing.SampleConsumer`: a neutral project that uses only the public surface.

## Build

    dotnet build Cdax.Testing.slnx -c Release
    dotnet test tests/Cdax.Testing.Tests/Cdax.Testing.Tests.csproj -c Release
    dotnet format Cdax.Testing.slnx --verify-no-changes

Requires the .NET 11 SDK for the build (see `global.json`); the net10.0 target builds with it too.

## Stability

Version `0.1.0` is the first release. Public API changes follow SemVer: a removed or renamed public member is a major
bump. The replay fixture format is `1`; a format change bumps `ReplayFixture.CurrentFormat`.

## Licence

AGPL-3.0-only. Copyright (c) 2026 The Bazaar Authors. See `LICENSE`.
