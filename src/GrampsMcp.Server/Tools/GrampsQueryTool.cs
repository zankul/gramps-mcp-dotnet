using System.ComponentModel;
using System.Text.Json;
using GrampsMcp.Server.Gramps;
using ModelContextProtocol.Server;

namespace GrampsMcp.Server.Tools;

[McpServerToolType]
public sealed class GrampsQueryTool(GrampsApiClient apiClient)
{
    [McpServerTool(Name = "gramps_query")]
    [Description(
        "Filter one object type with a GOQL (Gramps Object Query Language) expression, for structural " +
        "conditions gramps_search can't express: counts, dates, relationships. To find something by " +
        "name or text, use gramps_search first. GOQL looks like a Python condition: compare with == " +
        "(not =), combine with and/or/not, put text in quotes. Examples for person: " +
        "\"surname == 'Smith' and gender == Person.MALE\"; \"'ann' in given_name\" (contains); " +
        "\"0 < birth.date.sortval < Date('Jan 1, 1850')\" (an unknown date is 0, so keep the lower bound); " +
        "\"death.date.sortval is None\"; " +
        "\"len(families) >= 3\"; \"any(e.place.title == 'Oslo' for e in events)\". For family: " +
        "\"len(children) > 2\"; \"father.surname > '' and father.surname == mother.surname\" " +
        "(two missing values count as equal, so rule them out). Results can't be sorted or aggregated. An invalid expression returns the upstream error, which names the column or lists " +
        "the valid fields, so it can be corrected and retried. Results are profiled by default " +
        "(self,families,events), resolving handles into readable text; pass profile: \"none\" to opt out.")]
    public async Task<GrampsListResult<JsonElement>> QueryAsync(
        [Description("Object type: person, family, event, place, citation, source, repository, media, note. Tags can't be queried.")]
        string type,
        [Description("GOQL filter expression, e.g. \"len(families) >= 3\" or \"surname == 'Smith' and gender == Person.MALE\".")]
        string goql,
        [Description("Page number, starting at 1.")] int page = 1,
        [Description("Results per page. Defaults to ~20 (not the server cap) to keep results self-contained; raise explicitly up to the server-capped max for more.")] int? pagesize = null,
        [Description("Profile sections to include, e.g. 'self,families,events'. Events only accept 'self' (and 'all', 'references'). Pass 'none' to disable.")]
        string? profile = null,
        [Description("Related-object keys to expand inline, e.g. 'family_list,event_ref_list'. Use 'all' for everything.")]
        IReadOnlyList<string>? extend = null,
        [Description("Top-level keys to include in each item; all others are omitted.")]
        IReadOnlyList<string>? keys = null,
        [Description("Top-level keys to omit from each item.")]
        IReadOnlyList<string>? skipkeys = null,
        CancellationToken cancellationToken = default)
    {
        var request = new GrampsGoqlRequest
        {
            Goql = goql,
            Page = page,
            PageSize = pagesize,
            Profile = profile,
            Extend = extend,
            Keys = keys,
            SkipKeys = skipkeys,
        };
        return await GrampsToolErrors.TranslateAsync(() =>
        {
            var path = GrampsObjectTypes.ResolveQueryablePath(type);
            return apiClient.QueryAsync<JsonElement>(path, request, cancellationToken);
        });
    }
}
