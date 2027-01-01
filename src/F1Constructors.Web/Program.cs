using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using F1Constructors.Core;
using F1Constructors.Web;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddHttpClient("f1api", client =>
{
    client.BaseAddress = new Uri("https://f1api.dev/");
    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddHttpClient("openf1", client =>
{
    client.BaseAddress = new Uri("https://api.openf1.org/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient("openf1-graphs", client =>
{
    client.BaseAddress = new Uri("https://api.openf1.org/");
    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddHttpClient("local", client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
});

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IDelay, SystemDelay>();
builder.Services.AddSingleton(sp => new OpenF1RequestLimiter(
    sp.GetRequiredService<IClock>(),
    sp.GetRequiredService<IDelay>()));
builder.Services.AddSingleton(sp => new SessionGraphCache(sp.GetRequiredService<IClock>()));
builder.Services.AddScoped<IResponseCache, BrowserResponseCache>();
builder.Services.AddScoped<IFavouritesStore, BrowserFavouritesStore>();
builder.Services.AddScoped<SeasonContext>();
builder.Services.AddScoped<MotionService>();
builder.Services.AddScoped<ChartService>();
builder.Services.AddScoped<IOpenF1Client>(sp =>
    new OpenF1Client(
        sp.GetRequiredService<IHttpClientFactory>().CreateClient("openf1"),
        sp.GetRequiredService<IClock>(),
        sp.GetRequiredService<IResponseCache>(),
        sp.GetRequiredService<OpenF1RequestLimiter>()));
builder.Services.AddScoped<ISessionGraphClient>(sp =>
    new OpenF1SessionGraphClient(
        sp.GetRequiredService<IHttpClientFactory>().CreateClient("openf1-graphs"),
        sp.GetRequiredService<OpenF1RequestLimiter>(),
        sp.GetRequiredService<IDelay>()));
builder.Services.AddScoped<ISessionGraphService>(sp =>
    new SessionGraphService(
        sp.GetRequiredService<ISessionGraphClient>(),
        sp.GetRequiredService<SessionGraphCache>(),
        sp.GetRequiredService<IClock>(),
        sp.GetRequiredService<OpenF1RequestLimiter>()));
builder.Services.AddScoped<MediaService>(sp =>
    new MediaService(
        sp.GetRequiredService<IHttpClientFactory>().CreateClient("local"),
        sp.GetRequiredService<IF1Catalog>(),
        sp.GetRequiredService<IOpenF1Client>()));

builder.Services.AddScoped<IConstructorsChampionshipClient>(sp =>
    new ConstructorsChampionshipClient(CreateClient(sp)));
builder.Services.AddScoped<IDriversChampionshipClient>(sp =>
    new DriversChampionshipClient(CreateClient(sp)));
builder.Services.AddScoped<ISeasonCalendarClient>(sp =>
    new SeasonCalendarClient(CreateClient(sp)));
builder.Services.AddScoped<IWeekendResultsClient>(sp =>
    new WeekendResultsClient(CreateClient(sp)));
builder.Services.AddScoped<IEntityClient>(sp =>
    new EntityClient(CreateClient(sp)));
builder.Services.AddScoped<ISeasonsClient>(sp =>
    new SeasonsClient(CreateClient(sp)));
builder.Services.AddScoped<IF1Catalog, F1Catalog>();

await builder.Build().RunAsync();

static HttpClient CreateClient(IServiceProvider services) =>
    services.GetRequiredService<IHttpClientFactory>().CreateClient("f1api");
