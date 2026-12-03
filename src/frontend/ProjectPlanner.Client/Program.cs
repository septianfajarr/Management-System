using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ProjectPlanner.Client;
using ProjectPlanner.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["Api:BaseUrl"];
var baseAddress = string.IsNullOrWhiteSpace(apiBaseUrl)
    ? builder.HostEnvironment.BaseAddress
    : apiBaseUrl;

builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(baseAddress),
    Timeout = TimeSpan.FromSeconds(30),
});

builder.Services.AddAuthorizationCore();
builder.Services.AddSingleton<AuthSession>();
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<AuthenticationStateProvider, JwtAuthenticationStateProvider>();

var host = builder.Build();

// Pulihkan sesi dari refresh cookie sebelum UI pertama dirender agar route
// guard tidak sempat menampilkan halaman login bagi pengguna yang masih login.
await host.Services.GetRequiredService<AuthService>().InitializeAsync();

await host.RunAsync();
