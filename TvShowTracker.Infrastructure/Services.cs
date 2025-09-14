using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using TvShowTracker.Core;

namespace TvShowTracker.Infrastructure;

public class TvShowService : ITvShowService
{
    private readonly AppDbContext _db;
    public TvShowService(AppDbContext db) { _db = db; }

    public async Task<PagedResult<TvShow>> GetShowsAsync(Genre? genre, ShowType? type, string? search, string? sortBy, bool desc, int page, int pageSize, CancellationToken ct)
    {
        var query = _db.TvShows.AsNoTracking().Include(s => s.Episodes).AsQueryable();

        if (genre.HasValue)
            query = query.Where(s => s.Genres.Contains(genre.Value));
        if (type.HasValue)
            query = query.Where(s => s.Type == type.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Name.Contains(search));

        query = (sortBy?.ToLowerInvariant()) switch
        {
            "name" => desc ? query.OrderByDescending(s => s.Name) : query.OrderBy(s => s.Name),
            "premiered" => desc ? query.OrderByDescending(s => s.Premiered) : query.OrderBy(s => s.Premiered),
            "rating" => desc ? query.OrderByDescending(s => s.Rating) : query.OrderBy(s => s.Rating),
            _ => query.OrderBy(s => s.Id)
        };

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<TvShow>(items, total, page, pageSize);
    }

    public Task<TvShow?> GetShowWithEpisodesAsync(int id, CancellationToken ct)
    {
        return _db.TvShows.AsNoTracking()
            .Include(s => s.Episodes)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<IReadOnlyList<Actor>> GetFeaturedActorsAsync(int showId, CancellationToken ct)
    {
        var actors = await _db.TvShowActors.AsNoTracking()
            .Where(x => x.TvShowId == showId && x.IsFeatured)
            .Include(x => x.Actor)
            .Select(x => x.Actor!)
            .ToListAsync(ct);
        return actors;
    }

}

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    public UserService(AppDbContext db) { _db = db; }

    public async Task<User> RegisterAsync(string email, string password, CancellationToken ct)
    {
        var exists = await _db.Users.AnyAsync(u => u.Email == email, ct);
        if (exists) throw new InvalidOperationException("Email already registered");
        var user = new User { Email = email, PasswordHash = Hash(password) };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return user;
    }

    public Task<User?> AuthenticateAsync(string email, string password, CancellationToken ct)
    {
        var hash = Hash(password);
        return _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == hash, ct);
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken ct) => _db.Users.FindAsync([id], ct).AsTask();

    private static string Hash(string input)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}

public class FavoriteService : IFavoriteService
{
    private readonly AppDbContext _db;
    public FavoriteService(AppDbContext db) { _db = db; }

    public async Task AddFavoriteAsync(int userId, int showId, CancellationToken ct)
    {
        var exists = await _db.Favorites.AnyAsync(f => f.UserId == userId && f.TvShowId == showId, ct);
        if (!exists)
        {
            _db.Favorites.Add(new Favorite { UserId = userId, TvShowId = showId });
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task RemoveFavoriteAsync(int userId, int showId, CancellationToken ct)
    {
        var fav = await _db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.TvShowId == showId, ct);
        if (fav != null)
        {
            _db.Favorites.Remove(fav);
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<IReadOnlyList<TvShow>> GetFavoritesAsync(int userId, CancellationToken ct)
    {
        var shows = await _db.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId)
            .Include(f => f.TvShow)
            .Select(f => f.TvShow!)
            .ToListAsync(ct);
        return shows;
    }
}

