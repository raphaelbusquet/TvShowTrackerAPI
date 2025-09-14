using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TvShowTracker.Core;
using TvShowTracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=tvshowtracker.db";
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddScoped<ITvShowService, TvShowService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();

var episodateOptions = new EpisodateOptions();
builder.Configuration.GetSection("Episodate").Bind(episodateOptions);

builder.Services.AddSingleton(episodateOptions);
builder.Services.AddHttpClient<EpisodateClient>();
builder.Services.AddHostedService<ImportHostedService>();

var jwtKey = builder.Configuration["Jwt:Key"] ?? "dev-secret-key-minimum-32-chars-length-123456";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "TvShowTracker";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "TvShowTrackerAudience";
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = signingKey
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/shows", async (
    ITvShowService service,
    string? genre,
    string? type,
    string? search,
    string? sortBy,
    bool? desc,
    int page = 1,
    int pageSize = 20,
    CancellationToken ct = default) =>
{
    Genre? parsedGenre = Enum.TryParse<Genre>(genre, true, out var g) ? g : null;
    ShowType? parsedType = Enum.TryParse<ShowType>(type, true, out var t) ? t : null;
    var result = await service.GetShowsAsync(parsedGenre, parsedType, search, sortBy, desc ?? false, Math.Max(1, page), Math.Min(100, Math.Max(1, pageSize)), ct);
    return Results.Ok(result);
});


app.MapGet("/shows/{id:int}", async (int id, ITvShowService service, CancellationToken ct) =>
{
    var show = await service.GetShowWithEpisodesAsync(id, ct);
    return show is null ? Results.NotFound() : Results.Ok(show);
});

app.MapGet("/shows/{id:int}/actors", async (int id, ITvShowService service, CancellationToken ct) =>
{
    var actors = await service.GetFeaturedActorsAsync(id, ct);
    return Results.Ok(actors);
});

app.MapPost("/auth/register", async (IUserService users, string email, string password, CancellationToken ct) =>
{
    var user = await users.RegisterAsync(email, password, ct);
    return Results.Ok(new { user.Id, user.Email });
});

app.MapPost("/auth/login", async (IUserService users, string email, string password, CancellationToken ct) =>
{
    var user = await users.AuthenticateAsync(email, password, ct);
    if (user is null) return Results.Unauthorized();

    var claims = new List<Claim>
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email)
    };

    var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        expires: DateTime.UtcNow.AddHours(8),
        signingCredentials: creds);

    var jwt = new JwtSecurityTokenHandler().WriteToken(token);
    return Results.Ok(new { access_token = jwt });
});

app.MapPost("/favorites/{showId:int}", async (int showId, ClaimsPrincipal user, IFavoriteService favorites, CancellationToken ct) =>
{
    if (!int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
    {
        var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        if (!int.TryParse(sub, out userId)) return Results.Unauthorized();
    }
    await favorites.AddFavoriteAsync(userId, showId, ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapDelete("/favorites/{showId:int}", async (int showId, ClaimsPrincipal user, IFavoriteService favorites, CancellationToken ct) =>
{
    var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
    if (!int.TryParse(sub, out var userId)) return Results.Unauthorized();
    await favorites.RemoveFavoriteAsync(userId, showId, ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapGet("/favorites", async (ClaimsPrincipal user, IFavoriteService favorites, CancellationToken ct) =>
{
    var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
    if (!int.TryParse(sub, out var userId)) return Results.Unauthorized();
    var shows = await favorites.GetFavoritesAsync(userId, ct);
    return Results.Ok(shows);
}).RequireAuthorization();

app.Run();
