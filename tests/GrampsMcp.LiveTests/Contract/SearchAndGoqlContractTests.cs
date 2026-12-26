using System.Text.Json;
using GrampsMcp.LiveTests.LiveStack;
using GrampsMcp.Server.Gramps;
using GrampsMcp.Server.Tools;
using ModelContextProtocol;

namespace GrampsMcp.LiveTests.Contract;

/// <summary>
/// Verifies search's <c>type</c> filter, plus a small number of GOQL
/// cases, against a real server. Search's total hit counts below were read back from the live
/// stack for the query <see cref="ExampleTree.CommonSearchSurname"/> ("Ball") before being written
/// as assertions: 21 person hits, 11 family hits, 36 event hits (person+family+event = 68, matching
/// <see cref="ExampleTree.CommonSearchSurnameHitCount"/>, which is an untyped/unfiltered count).
/// </summary>
[Trait("Tier", "Live")]
[Collection(LiveGrampsCollection.Name)]
public class SearchAndGoqlContractTests(LiveGrampsFixture fixture)
{
    private static readonly string[] PersonAndFamilyTypes = ["person", "family"];

    // Read back from the live stack for ExampleTree.CommonSearchSurname (see class-level doc
    // comment) — reused across two tests below so a future dataset re-capture updates one spot.
    private const int CommonSearchSurnamePersonHitCount = 21;


    [Fact]
    public async Task SearchAsync_TypeRestrictedToPerson_ReturnsOnlyPersonHits()
    {
        LiveStackGate.Require(fixture);

        var request = new GrampsSearchRequest { Query = ExampleTree.CommonSearchSurname, PageSize = 100, Types = ["person"] };
        var result = await fixture.ApiClient.SearchAsync(request, CancellationToken.None);

        Assert.Equal(CommonSearchSurnamePersonHitCount, result.Total);
        Assert.All(result.Items, hit => Assert.Equal("person", hit.ObjectType));
    }

    [Fact]
    public async Task SearchAsync_TypeRestrictedToPersonAndFamily_ExcludesEventHits()
    {
        LiveStackGate.Require(fixture);

        var request = new GrampsSearchRequest
        {
            Query = ExampleTree.CommonSearchSurname,
            PageSize = 100,
            Types = ["person", "family"],
        };
        var result = await fixture.ApiClient.SearchAsync(request, CancellationToken.None);

        Assert.Equal(32, result.Total);
        Assert.All(result.Items, hit => Assert.Contains(hit.ObjectType, PersonAndFamilyTypes));
        Assert.DoesNotContain(result.Items, hit => hit.ObjectType == "event");
    }

    [Fact]
    public async Task SearchAsync_TypeOmitted_IncludesEventHitsAlongsidePersonAndFamily()
    {
        LiveStackGate.Require(fixture);

        var request = new GrampsSearchRequest { Query = ExampleTree.CommonSearchSurname, PageSize = 100 };
        var result = await fixture.ApiClient.SearchAsync(request, CancellationToken.None);

        Assert.Equal(ExampleTree.CommonSearchSurnameHitCount, result.Total);
        Assert.Contains(result.Items, hit => hit.ObjectType == "event");
    }

    [Fact]
    public async Task GrampsSearchTool_TypeRestrictedToPerson_ReturnsOnlyPersonHits()
    {
        LiveStackGate.Require(fixture);

        var tool = new GrampsSearchTool(fixture.ApiClient);
        var result = await tool.SearchAsync(
            ExampleTree.CommonSearchSurname, types: ["person"], page: 1, pagesize: 100, CancellationToken.None);

        Assert.Equal(CommonSearchSurnamePersonHitCount, result.Total);
        Assert.All(result.Items, hit => Assert.Equal("person", hit.ObjectType));
    }

    /// <summary>
    /// A computed count over a collection. The anchor person (3 families) is one of exactly two people
    /// in the tree with three or more, the other being I0368/HI0KQCG9TGT5AAIPU.
    /// </summary>
    [Fact]
    public async Task Goql_ThreeOrMoreFamilies_ReturnsExactlyTwoPeopleIncludingAnchor()
    {
        LiveStackGate.Require(fixture);

        var tool = new GrampsQueryTool(fixture.ApiClient);
        var result = await tool.QueryAsync("person", "len(families) >= 3", page: 1, pagesize: 10, keys: null, cancellationToken: CancellationToken.None);

        Assert.Equal(2, result.Total);
        Assert.Contains(result.Items, item => item.GetProperty("handle").GetString() == ExampleTree.AnchorPersonHandle);
    }

    [Fact]
    public async Task Goql_GrampsIdEqualsAnchorId_ReturnsExactlyOneMatchingHandle()
    {
        LiveStackGate.Require(fixture);

        var request = new GrampsGoqlRequest { Goql = $"gramps_id == '{ExampleTree.AnchorPersonGrampsId}'", PageSize = 10 };
        var result = await fixture.ApiClient.QueryAsync<JsonElement>("/api/people/", request, CancellationToken.None);

        Assert.Equal(1, result.Total);
        Assert.Equal(ExampleTree.AnchorPersonHandle, result.Items[0].GetProperty("handle").GetString());
    }

    /// <summary>Every type the tools advertise must accept a filter, and every example in the
    /// <c>gramps_query</c>/<c>gramps_count</c> descriptions must be valid GOQL — a model copies them.</summary>
    [Theory]
    [InlineData("person", "surname == 'Smith' and gender == Person.MALE")]
    [InlineData("person", "'ann' in given_name")]
    [InlineData("person", "death.date.sortval is None")]
    [InlineData("person", "any(e.place.title == 'Oslo' for e in events)")]
    [InlineData("family", "len(children) > 2")]
    [InlineData("event", "gramps_id != ''")]
    [InlineData("place", "gramps_id != ''")]
    [InlineData("citation", "gramps_id != ''")]
    [InlineData("source", "gramps_id != ''")]
    [InlineData("repository", "gramps_id != ''")]
    [InlineData("media", "gramps_id != ''")]
    [InlineData("note", "gramps_id != ''")]
    public async Task GrampsCountTool_AcceptsDocumentedExamplesAndTypes(string type, string goql)
    {
        LiveStackGate.Require(fixture);

        var total = await new GrampsCountTool(fixture.ApiClient).CountAsync(type, goql, CancellationToken.None);

        Assert.True(total >= 0);
    }

    /// <summary>Two documented examples carry a guard, because the obvious form silently matches too
    /// much: an unknown date has sortval 0, and two missing or empty surnames compare as equal.</summary>
    [Theory]
    [InlineData("person", "0 < birth.date.sortval < Date('Jan 1, 1850')", 517, "birth.date.sortval < Date('Jan 1, 1850')", 747)]
    [InlineData("family", "father.surname > '' and father.surname == mother.surname", 12, "father.surname == mother.surname", 15)]
    [InlineData("family", "father is None and father.surname > ''", 0, "father is None and father.surname != ''", 2)]
    public async Task GrampsCountTool_GuardedExamples_ExcludeUnknownValues(
        string type, string guarded, int expectedGuarded, string unguarded, int expectedUnguarded)
    {
        LiveStackGate.Require(fixture);
        var tool = new GrampsCountTool(fixture.ApiClient);

        Assert.Equal(expectedGuarded, await tool.CountAsync(type, guarded, CancellationToken.None));
        Assert.Equal(expectedUnguarded, await tool.CountAsync(type, unguarded, CancellationToken.None));
    }

    [Fact]
    public async Task GrampsQueryTool_OnUnknownField_ReturnsTheValidFields()
    {
        LiveStackGate.Require(fixture);

        var exception = await Assert.ThrowsAsync<McpException>(() => new GrampsQueryTool(fixture.ApiClient)
            .QueryAsync("person", "nosuchfield == 1", cancellationToken: CancellationToken.None));

        Assert.Contains("nosuchfield", exception.Message);
        Assert.Contains("given_name", exception.Message);
    }
}
