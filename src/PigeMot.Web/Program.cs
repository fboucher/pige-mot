using PigeMot.Web.Components;
using PigeMot.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var dataApiUrl = builder.Configuration["DataApi:BaseUrl"]
    ?? throw new InvalidOperationException("DataApi:BaseUrl is not configured.");
builder.Services.AddHttpClient<DataApiClient>(client => client.BaseAddress = new Uri(dataApiUrl));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
