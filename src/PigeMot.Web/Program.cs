using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PigeMot.Web;
using PigeMot.Web.Accounts;
using PigeMot.Web.Components;
using PigeMot.Web.Data;
using PigeMot.Web.Game;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var dataApiUrl = builder.Configuration["DataApi:BaseUrl"]
    ?? throw new InvalidOperationException("DataApi:BaseUrl is not configured.");
builder.Services.AddHttpClient<DataApiClient>(client => client.BaseAddress = new Uri(dataApiUrl));

// The keys sign the session cookies. Kept on a volume, they survive a redeploy, and so do the sessions.
builder.Services.AddDataProtection()
    .SetApplicationName("PigeMot")
    .PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration["Keys:Path"] ?? "/data/keys"));

builder.Services.AddTrustedProxies(builder.Configuration["TrustedProxies"]);
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SignInLimiter>();
builder.Services.AddScoped<SessionValidator>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "pigemot";
        options.LoginPath = "/connexion";
        options.AccessDeniedPath = "/acces-refuse";
        // Renewed while the player keeps playing, so signing in again is rare.
        options.ExpireTimeSpan = TimeSpan.FromDays(365);
        options.SlidingExpiration = true;
        options.EventsType = typeof(SessionValidator);
    })
    .AddGoogleSignIn(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.Configure<CoinOptions>(builder.Configuration.GetSection("Coins"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<GameCalendar>();
builder.Services.AddSingleton<ImageStore>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<ImageBank>();
builder.Services.AddScoped<PuzzleAdminService>();
builder.Services.AddScoped<PuzzleBank>();
builder.Services.Configure<SuggestionOptions>(builder.Configuration.GetSection("Suggestions"));
builder.Services.AddSingleton<PuzzleSuggester>();
builder.Services.AddScoped<WordIdeaService>();
builder.Services.Configure<GeneratorOptions>(builder.Configuration.GetSection("Generator"));
builder.Services.AddSingleton<PuzzleReviewer>();
builder.Services.AddScoped<PuzzleGenerator>();
builder.Services.AddSingleton<GeneratorService>();
builder.Services.AddHostedService(services => services.GetRequiredService<GeneratorService>());
builder.Services.Configure<PhotoOptions>(builder.Configuration.GetSection("Photos"));
builder.Services.AddHttpClient<PhotoSearch>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.MaxResponseContentBufferSize = ImageStore.MaxBytes;
});

var app = builder.Build();

await StartupData.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();

app.MapGet("/images/{id:guid}", (Guid id, ImageStore images, HttpContext context) =>
{
    if (images.Find(id) is not { } image)
    {
        return Results.NotFound();
    }
    // An image never changes once it has its id.
    context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return Results.File(image.Path, image.ContentType);
}).RequireAuthorization();

// The form parameter is what makes ASP.NET Core check the antiforgery token.
app.MapPost("/deconnexion", async (HttpContext context, [FromForm] string? _) =>
{
    await context.SignOutAsync();
    return Results.LocalRedirect("/connexion");
});

// Built in a temporary file, because a zip is not written in one pass.
app.MapGet("/admin/export", async (PuzzleBank bank) =>
{
    var file = new FileStream(
        Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()), FileMode.CreateNew, FileAccess.ReadWrite,
        FileShare.None, 81920, FileOptions.DeleteOnClose);
    await bank.ExportAsync(file);
    file.Position = 0;
    return Results.File(file, "application/zip", "pige-mot-mots.zip");
}).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

app.MapGoogleSignIn();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
