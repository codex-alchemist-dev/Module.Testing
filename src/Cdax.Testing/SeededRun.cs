namespace Cdax.Testing;

/// <summary>
/// Runs a seeded test body. If the body throws, the seed (and the clock, when given) is written to the log so the
/// failure can be replayed with <see cref="TestSeed.EnvironmentVariable"/>. The original exception is rethrown unchanged.
/// </summary>
public static class SeededRun
{
    /// <summary>The key under which the seed is stored in <see cref="Exception.Data"/>.</summary>
    public const string SeedDataKey = "Cdax.Testing.Seed";

    /// <summary>Runs <paramref name="body"/> with <paramref name="seed"/>, logging the seed if it throws.</summary>
    /// <param name="seed">The seed passed to the body.</param>
    /// <param name="body">The test body.</param>
    /// <param name="clock">Optional clock whose state is logged on failure.</param>
    /// <param name="log">Where the failure line goes. Defaults to standard error.</param>
    public static void Execute(TestSeed seed, Action<TestSeed> body, FakeClock? clock = null, TextWriter? log = null) =>
        Execute(seed, s => { body(s); return 0; }, clock, log);

    /// <summary>Runs <paramref name="body"/> with <paramref name="seed"/> and returns its result, logging the seed if it throws.</summary>
    /// <typeparam name="T">The body's result type.</typeparam>
    /// <param name="seed">The seed passed to the body.</param>
    /// <param name="body">The test body.</param>
    /// <param name="clock">Optional clock whose state is logged on failure.</param>
    /// <param name="log">Where the failure line goes. Defaults to standard error.</param>
    /// <returns>The body's result.</returns>
    public static T Execute<T>(TestSeed seed, Func<TestSeed, T> body, FakeClock? clock = null, TextWriter? log = null)
    {
        try
        {
            return body(seed);
        }
        catch (Exception ex)
        {
            ex.Data[SeedDataKey] = seed.Value;
            (log ?? Console.Error).WriteLine(Describe(seed, clock));
            throw;
        }
    }

    private static string Describe(TestSeed seed, FakeClock? clock)
    {
        var clockText = clock is null ? string.Empty : $" clock={clock}";
        return $"Cdax test failed: seed={seed}{clockText}. Replay with {TestSeed.EnvironmentVariable}={seed}.";
    }
}
