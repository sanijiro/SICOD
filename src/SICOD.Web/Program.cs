using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using System.Globalization;
using SICOD.Web.Configuration;
using SICOD.Web.Services;
using SICOD.Web;
using Supabase;

var culture = CultureInfo.GetCultureInfo("es-CR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<IApplicationStatusService, ApplicationStatusService>();
builder.Services.Configure<SicodOptions>(builder.Configuration.GetSection("Supabase"));
builder.Services.AddAuthorizationCore();
builder.Services.AddSingleton<BrowserSessionPersistence>();

var supabaseOptions = builder.Configuration.GetSection("Supabase").Get<SicodOptions>() ?? new SicodOptions();
if (!string.IsNullOrWhiteSpace(supabaseOptions.ResolvedUrl) &&
    !string.IsNullOrWhiteSpace(supabaseOptions.PublishableKey))
{
    builder.Services.AddSingleton(sp =>
    {
        var options = new SupabaseOptions
        {
            AutoRefreshToken = true,
            SessionHandler = sp.GetRequiredService<BrowserSessionPersistence>()
        };

        return new Client(supabaseOptions.ResolvedUrl, supabaseOptions.PublishableKey, options);
    });
}

builder.Services.AddSingleton<SupabaseAuthService>();
builder.Services.AddScoped<AdminUserService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddSingleton<SupabaseAuthenticationStateProvider>();
builder.Services.AddSingleton<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<SupabaseAuthenticationStateProvider>());

var host = builder.Build();
await host.RunAsync();
