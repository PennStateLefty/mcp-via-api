using Azure.Identity;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using ChatApp.Components;
using ChatApp.Services;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using OpenTelemetry.Resources;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Configuration — bind chat options from env vars / appsettings.
// ---------------------------------------------------------------------------
var chatOptions = new ChatOptions
{
    FoundryEndpoint = builder.Configuration["AZURE_AI_FOUNDRY_ENDPOINT"] ?? string.Empty,
    ChatDeployment = builder.Configuration["AZURE_AI_CHAT_DEPLOYMENT_NAME"] ?? "gpt-5.1",
    ApimGatewayUrl = builder.Configuration["APIM_GATEWAY_URL"] ?? string.Empty,
    ApimSubscriptionKey = builder.Configuration["APIM_SUBSCRIPTION_KEY"] ?? string.Empty,
    WorkdayMcpPath = builder.Configuration["WORKDAY_MCP_PATH"] ?? "workday-mcp/mcp",
    FinancialsMcpPath = builder.Configuration["FINANCIALS_MCP_PATH"] ?? "financials-mcp/mcp",
    FirmType = builder.Configuration["FIRM_TYPE"] ?? "legal",
    EnableAuth = builder.Configuration.GetValue<bool>("ENABLE_AUTH"),
};
builder.Services.AddSingleton(chatOptions);

// Keyless Foundry data-plane access: managed identity in Azure, az login locally.
builder.Services.AddSingleton<Azure.Core.TokenCredential>(_ => new Azure.Identity.DefaultAzureCredential());

builder.Services.AddHttpClient<FoundryChatService>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(3);
});

// ---------------------------------------------------------------------------
// Optional Entra OIDC sign-in (confidential client). Disabled by default so the
// app runs anonymously for a quick demo; enable via ENABLE_AUTH=true once the
// Entra app registration exists (see scripts/setup-entra.sh).
// ---------------------------------------------------------------------------
if (chatOptions.EnableAuth)
{
    builder.Services
        .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"))
        .EnableTokenAcquisitionToCallDownstreamApi(
            builder.Configuration.GetSection("DownstreamApi:Scopes").Get<string[]>() ?? [])
        .AddInMemoryTokenCaches();

    builder.Services.AddControllersWithViews().AddMicrosoftIdentityUI();
    builder.Services.AddAuthorization(options =>
    {
        // Require an authenticated user by default when auth is enabled.
        options.FallbackPolicy = options.DefaultPolicy;
    });
}

// ---------------------------------------------------------------------------
// Telemetry — distributed tracing into Application Insights (chat -> APIM -> backends).
// ---------------------------------------------------------------------------
if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("chat-app"))
        .UseAzureMonitor();
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpContextAccessor();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseAntiforgery();

// Serve framework + wwwroot assets. MapStaticAssets provides the endpoint-based
// (fingerprinted) static assets used by Blazor Web Apps in .NET 9/10, and
// UseStaticFiles serves the physical files published under wwwroot/_framework
// (belt-and-suspenders so /_framework/blazor.web.js is always reachable).
app.UseStaticFiles();
app.MapStaticAssets();

if (chatOptions.EnableAuth)
{
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
}

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapHealthChecks("/healthz");

app.Run();
