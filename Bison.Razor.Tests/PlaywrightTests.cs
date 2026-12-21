
using Microsoft.Playwright;
using Deque.AxeCore.Playwright;
using Microsoft.EntityFrameworkCore;
using Bison.Infrastructure;
using Xunit;

namespace Bison.Razor.Tests;

public class PlaywrightTests
{
    [Fact]
    public async Task RegisteredUserCanCreateObservation()
    {
        using var testDatabase = new TestDatabase();

        using var appHelper = new RazorAppHelper(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Bison.Razor"),
            testDatabase);

        using var playwright = await Playwright.CreateAsync();

        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = true
            });

        var page = await browser.NewPageAsync();

        // Register a new user.
        await page.GotoAsync("http://127.0.0.1:5274/Identity/Account/Register");

        await page.Locator("#Input_Name").FillAsync("BrowserTester");
        await page.Locator("#Input_Email").FillAsync("browser@test.com");
        await page.Locator("#Input_Password").FillAsync("Test123!");
        await page.Locator("#Input_ConfirmPassword").FillAsync("Test123!");

        await page.Locator("#registerSubmit").ClickAsync();

        // Verify that the registered user can see the achievements page.
        await page.GotoAsync("http://127.0.0.1:5274/Achievement");

        await Assertions.Expect(
            page.GetByRole(AriaRole.Heading, new() { Name = "Achievements" })
        ).ToBeVisibleAsync();

        await Assertions.Expect(
            page.GetByText("Blogger")
        ).ToBeVisibleAsync();

        await Assertions.Expect(
            page.GetByText("Locked").First
        ).ToBeVisibleAsync();

        // Verify that the registered user can see the observation box.
        await page.GotoAsync("http://127.0.0.1:5274/BrowserTester");

        await Assertions.Expect(
            page.Locator(".observationbox")
        ).ToBeVisibleAsync();

        // Check accessibility.
        var axeResults = await page.RunAxe();
        Assert.Empty(axeResults.Violations);

        // Submit an observation through the browser.
        var observationText = "A fox spotted by BrowserTester";

        await page.Locator("#ObservationText").FillAsync(observationText);
        await page.Locator("#NewObservationTaxonId").SelectOptionAsync("1");

        await page.GetByRole(
            AriaRole.Button,
            new() { Name = "Submit Observation" }
        ).ClickAsync();

        // Verify that the observation appears on the timeline.
        await Assertions.Expect(
            page.GetByText(observationText)
        ).ToBeVisibleAsync();

        // Verify that the observation was saved in the database.
        var options = new DbContextOptionsBuilder<BisonDBContext>()
            .UseSqlite($"Data Source={testDatabase.DbPath}")
            .Options;

        using var context = new BisonDBContext(options);

        var savedObservation = await context.Observations
            .Include(o => o.Author)
            .SingleAsync(o => o.Text == observationText);

        Assert.Equal("BrowserTester", savedObservation.Author.Name);
    }
}
