using Blazored.LocalStorage;
using Impostor.Client;
using Impostor.Client.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// HttpClient for API calls
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

// Local storage for persisting nickname
builder.Services.AddBlazoredLocalStorage();

// Game services - Singleton to ensure same instance across all pages
builder.Services.AddSingleton<IGameHubService, GameHubService>();
builder.Services.AddSingleton<IGameStateService, GameStateService>();

await builder.Build().RunAsync();
