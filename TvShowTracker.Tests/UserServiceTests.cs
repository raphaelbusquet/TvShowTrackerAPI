using Microsoft.EntityFrameworkCore;
using TvShowTracker.Infrastructure;
using Xunit;

namespace TvShowTracker.Tests;

public class UserServiceTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task Register_Then_Login_Succeeds()
    {
        using var db = CreateDb();
        var svc = new UserService(db);
        var user = await svc.RegisterAsync("a@b.com", "secret", default);
        var auth = await svc.AuthenticateAsync("a@b.com", "secret", default);
        Assert.NotNull(user);
        Assert.NotNull(auth);
        Assert.Equal(user.Id, auth!.Id);
    }

    [Fact]
    public async Task Login_With_Wrong_Password_Fails()
    {
        using var db = CreateDb();
        var svc = new UserService(db);
        await svc.RegisterAsync("a@b.com", "secret", default);
        var auth = await svc.AuthenticateAsync("a@b.com", "oops", default);
        Assert.Null(auth);
    }
}

