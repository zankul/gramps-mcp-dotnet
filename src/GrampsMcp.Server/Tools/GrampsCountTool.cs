using System.ComponentModel;
using GrampsMcp.Server.Gramps;
using ModelContextProtocol.Server;

namespace GrampsMcp.Server.Tools;

[McpServerToolType]
public sealed class GrampsCountTool(GrampsApiClient apiClient)
{
    [McpServerTool(Name = "gramps_count")]
    [Description(
        "Count objects of one type matching a GOQL expression, without returning the matching rows — " +
        "use instead of gramps_query when only the total is needed. Same syntax and constraints as " +
        "gramps_query: Python-like conditions such as \"len(families) >= 3\" or \"surname == 'Smith'\", " +
        "with == (not =) and quoted text. An invalid expression returns the upstream error verbatim.")]
    public async Task<int> CountAsync(
        [Description("Object type: person, family, event, place, citation, source, repository, media, note. Tags can't be queried.")]
        string type,
        [Description("GOQL filter expression, e.g. \"len(families) >= 3\" or \"surname == 'Smith' and gender == Person.MALE\".")]
        string goql,
        CancellationToken cancellationToken = default)
    {
        return await GrampsToolErrors.TranslateAsync(() =>
        {
            var path = GrampsObjectTypes.ResolveQueryablePath(type);
            return apiClient.CountAsync(path, goql, cancellationToken);
        });
    }
}
