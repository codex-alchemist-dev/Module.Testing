# Changelog

## 0.1.0

First release.

- `TestSeed`, `SeededRun`: seeds pinned by `CDAX_TEST_SEED`; failing runs log the seed.
- `DeterministicIds`: reproducible ids and bounded integers from a seed.
- `FakeClock`: a `TimeProvider` whose timers fire only when a test advances time.
- `Secrets.FakeSecrets`: obviously fake, scanner-shaped credential values.
- `Replay`: fixture loader, sanitizer, structural comparator. Record kinds `message`, `tool_call`, `model_request`,
  `model_response`, `trigger`. Format `1`.
- `LiveEval`: task-set loader, credential guard, live-eval runner over `ILiveEvalTarget`.
- Targets: `net10.0`, `net11.0`; `net12.0` advisory in CI.
- No package dependencies.
