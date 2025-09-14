using Microsoft.EntityFrameworkCore;
using TvShowTracker.Core;
using TvShowTracker.Infrastructure;
using Xunit;

namespace TvShowTracker.Tests;

public class TvShowServiceTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetShows_Paginates_And_Filters_By_Genre()
    {
        using var db = CreateDb();
        db.TvShows.Add(new TvShow { Name = "A", Genres = new List<Genre> { Genre.Drama }, Type = ShowType.Scripted });
        db.TvShows.Add(new TvShow { Name = "B", Genres = new List<Genre> { Genre.Comedy }, Type = ShowType.Scripted });
        db.TvShows.Add(new TvShow { Name = "C", Genres = new List<Genre> { Genre.Drama }, Type = ShowType.Scripted });
        await db.SaveChangesAsync();

        var svc = new TvShowService(db);
        var page1 = await svc.GetShowsAsync(Genre.Drama, null, null, "name", false, 1, 1, default);
        var page2 = await svc.GetShowsAsync(Genre.Drama, null, null, "name", false, 2, 1, default);

        Assert.Equal(2, page1.TotalCount);
        Assert.Single(page1.Items);
        Assert.Single(page2.Items);
        Assert.Equal("A", page1.Items.First().Name);
        Assert.Equal("C", page2.Items.First().Name);
    }
}

