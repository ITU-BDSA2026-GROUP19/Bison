using Xunit;

namespace Bison.Razor.Tests;

public class ObservationTests
{
    [Fact]
    public async Task ObservationPageDisplaysObservationDetails()
    {
        using var testDatabase = new TestDatabase();

        using var appHelper = new RazorAppHelper(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Bison.Razor"),
            testDatabase);

        int observationId = testDatabase.GetObservationId(
            "A big gray bird in a pond at DR byen");

        string response = await appHelper.GetAsync($"/ob/{observationId}");

        Assert.Contains("A big gray bird in a pond at DR byen", response);
        Assert.Contains("Peter", response);
    }

    [Fact]
    public async Task ObservationPageShowsEmptyCommentsAndProposals()
    {
        using var testDatabase = new TestDatabase();

        using var appHelper = new RazorAppHelper(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Bison.Razor"),
            testDatabase);

        int observationId = testDatabase.GetObservationId(
            "A big gray bird in a pond at DR byen");

        string response = await appHelper.GetAsync($"/ob/{observationId}");

        Assert.Contains("No comments yet.", response);
        Assert.Contains("No proposals yet.", response);
    }

    [Fact]
    public async Task ObservationPageReturnsNotFoundForUnknownId()
    {
        using var testDatabase = new TestDatabase();

        using var appHelper = new RazorAppHelper(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Bison.Razor"),
            testDatabase);

        using var response = await appHelper.GetResponseAsync("/ob/99999");

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ObservationPageDisplaysCommentsAndProposals()
    {
        using var testDatabase = new TestDatabase();
        testDatabase.AddCommentAndProposal();

        using var appHelper = new RazorAppHelper(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Bison.Razor"),
            testDatabase);

        int observationId = testDatabase.GetObservationId(
            "A big gray bird in a pond at DR byen");

        string response = await appHelper.GetAsync($"/ob/{observationId}");

        Assert.Contains("Beautiful bird!", response);
        Assert.Contains("Heron", response);
        Assert.Contains("Paul", response);
    }

    [Fact]
    public async Task ObservationPageRedirectsWhenIdIsZero()
    {
        using var testDatabase = new TestDatabase();

        using var appHelper = new RazorAppHelper(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Bison.Razor"),
            testDatabase);

        using var response = await appHelper.GetResponseAsync("/ob/0");

        Assert.Equal(
            System.Net.HttpStatusCode.Redirect,
            response.StatusCode);
    }
}