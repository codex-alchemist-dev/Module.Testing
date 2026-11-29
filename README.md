# Module.Testing (Cdax.Testing)

Shared test kit for .NET projects. Namespace and package: `Cdax.Testing`. No third-party package dependencies.

## What it contains

- `TestSeed`, `SeededRun`: seeds that can be pinned with `CDAX_TEST_SEED`; a failing run logs its seed.
- `DeterministicIds`: the same seed gives the same ids and numbers in the same order (SplitMix64).
- `FakeClock`: a controllable `TimeProvider`; timers fire only when the test advances time.
- `Secrets.FakeSecrets`: obviously fake, scanner-shaped credential values.
- `Replay.*`: replay fixtures, loader, comparator and sanitizer.
- `LiveEval.*`: task-set loader, credential guard and live-eval runner. The runner takes an `ILiveEvalTarget`, so it has no host dependency.

## What stays out

Provider code (Postgres fixtures, container helpers, UI headless harnesses) is not in this repo. Each host keeps its own provider modules.

## Portability rules (doc 85, section 3a)

- P-01: no host or consumer vocabulary in public types or XML docs.
- P-02: no `bazaar`-prefixed keys or variables. The seed variable is `CDAX_TEST_SEED`.
- P-03: no package references in `src/Cdax.Testing`.
- P-06: `samples/Cdax.Testing.SampleConsumer` uses only the public surface.
- P-07: tests use in-memory fakes only.

## Build

    dotnet build Cdax.Testing.slnx -c Release
    dotnet test tests/Cdax.Testing.Tests/Cdax.Testing.Tests.csproj -c Release
    dotnet format Cdax.Testing.slnx --verify-no-changes

Requires the .NET 11 SDK (see `global.json`).

## Licence

AGPL-3.0-only. Copyright (c) 2026 The Bazaar Authors.
