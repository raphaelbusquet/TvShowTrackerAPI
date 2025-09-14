using Microsoft.EntityFrameworkCore;


using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;
using TvShowTracker.Core;

namespace TvShowTracker.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<TvShow> TvShows => Set<TvShow>();
    public DbSet<Episode> Episodes => Set<Episode>();
    public DbSet<Actor> Actors => Set<Actor>();
    public DbSet<TvShowActor> TvShowActors => Set<TvShowActor>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Favorite> Favorites => Set<Favorite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var genreConverter = new ValueConverter<List<Genre>, string>(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<List<Genre>>(v, (JsonSerializerOptions?)null) ?? new List<Genre>()
        );

        var genreComparer = new ValueComparer<List<Genre>>(
            (c1, c2) => c1!.SequenceEqual(c2!),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList()
        );

        modelBuilder.Entity<TvShow>(b =>
        {
            b.Property(p => p.Name).IsRequired();
            b.Property(p => p.Genres).HasConversion(genreConverter, genreComparer);
        });

        modelBuilder.Entity<Episode>(b =>
        {
            b.HasOne(e => e.TvShow)
                .WithMany(s => s.Episodes)
                .HasForeignKey(e => e.TvShowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TvShowActor>(b =>
        {
            b.HasKey(x => new { x.TvShowId, x.ActorId });
            b.HasOne(x => x.TvShow)
                .WithMany(s => s.TvShowActors)
                .HasForeignKey(x => x.TvShowId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Actor)
                .WithMany(a => a.TvShowActors)
                .HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Favorite>(b =>
        {
            b.HasKey(x => new { x.UserId, x.TvShowId });
            b.HasOne(x => x.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.TvShow)
                .WithMany()
                .HasForeignKey(x => x.TvShowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<User>(b =>
        {
            b.Property(p => p.Email).IsRequired();
            b.HasIndex(p => p.Email).IsUnique();
            b.Property(p => p.PasswordHash).IsRequired();
        });
    }
}
