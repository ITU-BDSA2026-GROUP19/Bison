
using Microsoft.EntityFrameworkCore;
using Bison.Core;
using Bison.Infrastructure;
using Xunit;

namespace Bison.Razor.Tests;

public class AchievementServiceTests
{
    private static BisonDBContext CreateContext(TestDatabase database)
    {
        var options = new DbContextOptionsBuilder<BisonDBContext>()
            .UseSqlite($"Data Source={database.DbPath}")
            .Options;

        var context = new BisonDBContext(options);
        AchievementInitializer.SeedDatabase(context);

        return context;
    }

    [Fact]
    public async Task AwardAchievementsAsync_GrantsAchievementToAuthor()
    {
        using var database = new TestDatabase();
        using var context = CreateContext(database);

        var author = await context.Authors
            .SingleAsync(a => a.Email == "peter@example.com");

        var service = new AchievementService(
            new AchievementRepository(context),
            new PostRepository(context));

        await service.AwardAchievementsAsync(author, new List<string> { "Blogger" });

        var achievements = await context.Achievements
            .Include(a => a.Authors)
            .SingleAsync(a => a.Name == "Blogger");

        Assert.Contains(achievements.Authors, a => a.Email == author.Email);
    }

    [Fact]
    public async Task AwardAchievementsAsync_DoesNotGrantDuplicateAchievement()
    {
        using var database = new TestDatabase();
        using var context = CreateContext(database);

        var author = await context.Authors
            .SingleAsync(a => a.Email == "peter@example.com");

        var service = new AchievementService(
            new AchievementRepository(context),
            new PostRepository(context));

        await service.AwardAchievementsAsync(author, new List<string> { "Blogger" });
        await service.AwardAchievementsAsync(author, new List<string> { "Blogger" });

        var achievements = await context.Achievements
            .Include(a => a.Authors)
            .SingleAsync(a => a.Name == "Blogger");

        Assert.Single(achievements.Authors);
    }

    [Fact]
    public async Task AwardAchievementsAsync_IgnoresUnknownAchievement()
    {
        using var database = new TestDatabase();
        using var context = CreateContext(database);

        var author = await context.Authors
            .SingleAsync(a => a.Email == "peter@example.com");

        var service = new AchievementService(
            new AchievementRepository(context),
            new PostRepository(context));

        await service.AwardAchievementsAsync(author, new List<string> { "UnknownAchievement" });

        var achievements = await context.Achievements
            .Include(a => a.Authors)
            .ToListAsync();

        Assert.All(achievements, a =>
            Assert.DoesNotContain(a.Authors, authorEntry => authorEntry.Email == author.Email));
    }

    [Fact]
    public async Task AwardAchievementsAsync_GrantsCompletionistWhenAllSixAchievementsAreEarned()
    {
        using var database = new TestDatabase();
        using var context = CreateContext(database);

        var author = await context.Authors
            .SingleAsync(a => a.Email == "peter@example.com");

        var service = new AchievementService(
            new AchievementRepository(context),
            new PostRepository(context));

        var achievementNames = new List<string>
        {
            "Blogger",
            "Commentator",
            "Proposer",
            "Conversationalist",
            "TaxonomyHelper",
            "Photographer"
        };

        await service.AwardAchievementsAsync(author, achievementNames);

        var earnedAchievements = await context.Achievements
            .Include(a => a.Authors)
            .Where(a => a.Authors.Any(authorEntry => authorEntry.Email == author.Email))
            .Select(a => a.Name)
            .ToListAsync();

        Assert.Equal(7, earnedAchievements.Count);
        Assert.Contains("Completionist", earnedAchievements);
    }

    [Fact]
    public async Task GetAchievementsForAuthorAsync_ReturnsEarnedAndLockedAchievements()
    {
        using var database = new TestDatabase();
        using var context = CreateContext(database);

        var service = new AchievementService(
            new AchievementRepository(context),
            new PostRepository(context));

        await service.AwardAchievementsAsync(
            await context.Authors.SingleAsync(a => a.Email == "peter@example.com"),
            new List<string> { "Blogger" });

        var achievements = await service.GetAchievementsForAuthorAsync("peter@example.com");

        Assert.Equal(7, achievements.Count);
        Assert.Contains(achievements, a => a.Name == "Blogger" && a.IsEarned);
        Assert.Contains(achievements, a => a.Name == "Commentator" && !a.IsEarned);
    }

    [Fact]
    public async Task GetAchievementsForAuthorAsync_ReturnsEmptyListForUnknownAuthor()
    {
        using var database = new TestDatabase();
        using var context = CreateContext(database);

        var service = new AchievementService(
            new AchievementRepository(context),
            new PostRepository(context));

        var achievements = await service.GetAchievementsForAuthorAsync("unknown@example.com");

        Assert.Empty(achievements);
    }
}
