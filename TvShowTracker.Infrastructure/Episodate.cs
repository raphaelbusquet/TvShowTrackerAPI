using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TvShowTracker.Core;

namespace TvShowTracker.Infrastructure;

public class EpisodateOptions
{
    public string BaseUrl { get; set; } = "https://www.episodate.com/api";
    public int InitialPages { get; set; } = 1;
    public int IntervalMinutes { get; set; } = 120;
}

public class EpisodateClient
{
    private readonly HttpClient _http;
    private readonly EpisodateOptions _options;
    public EpisodateClient(HttpClient http, EpisodateOptions options)
    {
        _http = http;
        _options = options;
        _http.BaseAddress = new Uri(_options.BaseUrl);
    }

    public async Task<List<TvShow>> FetchPopularAsync(int pages, CancellationToken ct)
    {
        var shows = new List<TvShow>();
        for (int p = 1; p <= pages; p++)
        {
            try
            {
                var response = await _http.GetAsync($"/most-popular?page={p}", ct);
                if (!response.IsSuccessStatusCode) continue;
                
                var content = await response.Content.ReadAsStringAsync(ct);
                if (string.IsNullOrEmpty(content) || content.StartsWith('<')) continue;
                
                var resp = System.Text.Json.JsonSerializer.Deserialize<PopularResponse>(content);
                if (resp?.TvShows is null) continue;
                
                foreach (var s in resp.TvShows)
                {
                    shows.Add(new TvShow
                    {
                        Name = s.Name ?? string.Empty,
                        Summary = s.Permalink,
                        Type = ShowType.Scripted,
                        Genres = new List<Genre>(),
                        Premiered = null,
                        Rating = s.Rating
                    });
                }
            }
            catch (Exception)
            {
                continue;
            }
        }
        return shows;
    }

    private sealed class PopularResponse
    {
        public List<Item>? TvShows { get; set; }
    }
    private sealed class Item
    {
        public string? Name { get; set; }
        public string? Permalink { get; set; }
        public double? Rating { get; set; }
    }
}

public class ImportHostedService : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly EpisodateClient _client;
    private readonly EpisodateOptions _options;
    private readonly ILogger<ImportHostedService> _logger;

    public ImportHostedService(IServiceProvider sp, EpisodateClient client, EpisodateOptions options, ILogger<ImportHostedService> logger)
    {
        _sp = sp;
        _client = client;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await ImportOnce(stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(_options.IntervalMinutes), stoppingToken);
            await ImportOnce(stoppingToken);
        }
    }

    private async Task ImportOnce(CancellationToken ct)
    {
        try
        {
            var shows = await _client.FetchPopularAsync(_options.InitialPages, ct);
            using var scope = _sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            foreach (var incoming in shows)
            {
                var exists = await db.TvShows.FirstOrDefaultAsync(x => x.Name == incoming.Name, ct);
                if (exists is null)
                {
                    db.TvShows.Add(incoming);
                }
            }
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import failed");
        }
    }
}

