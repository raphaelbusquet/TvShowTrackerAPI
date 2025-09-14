using System.Security.Claims;

namespace TvShowTracker.Core;

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

public interface ITvShowService
{
    Task<PagedResult<TvShow>> GetShowsAsync(
        Genre? genre,
        ShowType? type,
        string? search,
        string? sortBy,
        bool desc,
        int page,
        int pageSize,
        CancellationToken ct);

    Task<TvShow?> GetShowWithEpisodesAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<Actor>> GetFeaturedActorsAsync(int showId, CancellationToken ct);
}

public interface IUserService
{
    Task<User> RegisterAsync(string email, string password, CancellationToken ct);
    Task<User?> AuthenticateAsync(string email, string password, CancellationToken ct);
    Task<User?> GetByIdAsync(int id, CancellationToken ct);
}

public interface IFavoriteService
{
    Task AddFavoriteAsync(int userId, int showId, CancellationToken ct);
    Task RemoveFavoriteAsync(int userId, int showId, CancellationToken ct);
    Task<IReadOnlyList<TvShow>> GetFavoritesAsync(int userId, CancellationToken ct);
}

