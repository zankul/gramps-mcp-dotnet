namespace GrampsMcp.LiveTests.Writes;

/// <summary>
/// The reserved <c>gramps_id</c> namespace write tests use for isolation, instead of a second
/// tree: every object a write test creates gets an explicit <c>ZZTEST-{runId}-{n}</c> ID, which
/// cannot collide with the seeded <c>example.gramps</c> data (its IDs are a single letter prefix
/// plus digits only — "I0155", "F0012" — never a hyphen; see <c>GrampsIdentifiers</c>) and can be
/// found again with one query per type via <see cref="ZzTestSweep"/>.
/// </summary>
internal static class ZzTestNamespace
{
    // One ID per test process, so a leftover object's gramps_id records which run created it —
    // useful when diagnosing a killed run's leftovers by hand. Collision with a previous run
    // doesn't matter for correctness (the sweep matches every run's IDs by prefix), only
    // for that diagnostic readability.
    private static readonly string RunId = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    private static int _counter;

    public const string Prefix = "ZZTEST-";

    /// <summary>Object types the sweep can reach: all but "tag", which Gramps Web has no filter
    /// rules for and which has no <c>gramps_id</c>.</summary>
    public static readonly IReadOnlyList<string> SweepableTypes =
        ["person", "family", "event", "place", "citation", "source", "repository", "media", "note"];

    /// <summary>A fresh, collision-proof Gramps ID in the reserved ZZTEST namespace, e.g.
    /// "ZZTEST-3F2A9C1B-4".</summary>
    public static string NextGrampsId() => $"{Prefix}{RunId}-{Interlocked.Increment(ref _counter)}";
}
