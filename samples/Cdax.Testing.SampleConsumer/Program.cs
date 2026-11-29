using Cdax.Testing;

// A neutral consumer: uses only the public kit surface (seed, ids, clock, seeded run).
var seed = new TestSeed(42);
var ids = new DeterministicIds(seed);
var clock = new FakeClock();

var first = ids.NextId("item");
var total = SeededRun.Execute(seed, s => s.Value + 1, clock);

Console.WriteLine($"seed={seed} first={first} total={total} utc={clock.GetUtcNow():O}");
return total == 43 && first.StartsWith("item_", StringComparison.Ordinal) ? 0 : 1;
