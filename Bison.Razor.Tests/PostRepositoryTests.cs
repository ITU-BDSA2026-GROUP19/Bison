using Microsoft.EntityFrameworkCore;
using Bison.Core;
using Bison.Infrastructure;
using Xunit;

namespace Bison.Razor.Tests;

public class PostRepositoryTests
{
    [Fact]
    public async Task AddPostAsync_SavesObservationToDatabase()
    {
        using var database = new TestDatabase();

        var options = new DbContextOptionsBuilder<BisonDBContext>()
            .UseSqlite($"Data Source={database.DbPath}")
            .Options;

        using var context = new BisonDBContext(options);

        var repository = new PostRepository(context);

        var author = await repository.GetAuthorByEmailAsync("paul@example.com");
        var taxon = await repository.GetTaxonByIdAsync(1);

        var observation = new Observation
        {
            Text = "A red fox in the forest",
            TimeStamp = DateTime.Now,
            Author = author!,
            Taxon = taxon!
        };

        await repository.AddPostAsync(observation);

        var savedObservation = await context.Observations
            .Include(o => o.Author)
            .Include(o => o.Taxon)
            .SingleAsync(o => o.Text == "A red fox in the forest");

        Assert.NotEqual(0, savedObservation.PostId);
        Assert.Equal("Paul", savedObservation.Author.Name);
        Assert.Equal("Heron", savedObservation.Taxon.VernacularName);
    }
}