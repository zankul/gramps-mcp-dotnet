namespace GrampsMcp.Server.Gramps;

/// <summary>
/// A GOQL (Gramps Object Query Language) filter request against a single object type's collection
/// endpoint. A filter has no sort or aggregation, so this carries only the pagination guardrail and
/// the same profile/extend/keys/skipkeys shaping params the plain list endpoints accept (see
/// <c>docs/PLAN.md</c> fact #16).
/// </summary>
public sealed record GrampsGoqlRequest
{
    public required string Goql { get; init; }

    public int Page { get; init; } = 1;

    public int? PageSize { get; init; }

    public string? Profile { get; init; }

    public IReadOnlyList<string>? Extend { get; init; }

    public IReadOnlyList<string>? Keys { get; init; }

    public IReadOnlyList<string>? SkipKeys { get; init; }
}
