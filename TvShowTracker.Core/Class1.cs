namespace TvShowTracker.Core;

public enum ShowType
{
    Scripted = 0,
    Reality = 1,
    Animation = 2,
    Documentary = 3,
    TalkShow = 4,
    Other = 5
}

public enum Genre
{
    Drama = 0,
    Comedy = 1,
    Action = 2,
    Adventure = 3,
    SciFi = 4,
    Fantasy = 5,
    Mystery = 6,
    Thriller = 7,
    Horror = 8,
    Romance = 9,
    Family = 10,
    Crime = 11,
    Documentary = 12,
    Animation = 13,
    Reality = 14
}

public class TvShow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public ShowType Type { get; set; }
    public List<Genre> Genres { get; set; } = new();
    public DateTime? Premiered { get; set; }
    public double? Rating { get; set; }
    public ICollection<Episode> Episodes { get; set; } = new List<Episode>();
    public ICollection<TvShowActor> TvShowActors { get; set; } = new List<TvShowActor>();
}

public class Episode
{
    public int Id { get; set; }
    public int TvShowId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int SeasonNumber { get; set; }
    public int EpisodeNumber { get; set; }
    public DateTime? AirDate { get; set; }
    public string? Summary { get; set; }
    public TvShow? TvShow { get; set; }
}

public class Actor
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime? Birthday { get; set; }
    public ICollection<TvShowActor> TvShowActors { get; set; } = new List<TvShowActor>();
}

public class TvShowActor
{
    public int TvShowId { get; set; }
    public int ActorId { get; set; }
    public bool IsFeatured { get; set; }
    public TvShow? TvShow { get; set; }
    public Actor? Actor { get; set; }
}

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
}

public class Favorite
{
    public int UserId { get; set; }
    public int TvShowId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public User? User { get; set; }
    public TvShow? TvShow { get; set; }
}
