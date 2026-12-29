using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using F1Constructors.Core;
using F1Constructors.Web;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddHttpClient<IConstructorsChampionshipClient, ConstructorsChampionshipClient>(client =>
{
    client.BaseAddress = new Uri("https://f1api.dev/");
});
builder.Services.AddHttpClient<IDriversChampionshipClient, DriversChampionshipClient>(client =>
{
    client.BaseAddress = new Uri("https://f1api.dev/");
});

await builder.Build().RunAsync();
