using MockWorkdayApi.Endpoints;
using MockWorkdayApi.McpTools;
using MockWorkdayApi.Services;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Resources;
using Shared.SeedData;
using Shared.SeedData.Models;

var builder = WebApplication.CreateBuilder(args);

// Resolve the firm flavor (legal | advisory) from configuration and load its shared,
// relationally-consistent dataset. The same FIRM_TYPE drives the Financials service.
var firmType = FirmProfile.Parse(builder.Configuration["FIRM_TYPE"]);
var seedData = SeedDataProvider.Get(firmType);
builder.Services.AddSingleton<SeedDataSet>(seedData);

// Register application services
builder.Services.AddSingleton<IManagingUnitService, ManagingUnitService>();
builder.Services.AddSingleton<IPersonService, PersonService>();

// OpenAPI 3.1 document generation
builder.Services.AddOpenApi();

// MCP server with Streamable HTTP transport
builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new()
        {
            Name = "MockWorkdayApi",
            Version = "1.0.0"
        };
    })
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Full distributed tracing, metrics, and logs via OpenTelemetry exported to Azure Monitor.
// Auto-instruments ASP.NET Core (incoming) and HttpClient (outgoing) with W3C trace-context
// propagation, so traces flow chat -> APIM -> this backend and render in the Application Map.
// Enabled only when a connection string is configured (injected in Azure; absent locally/in tests).
if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("mock-workday-api"))
        .UseAzureMonitor();
}

builder.Services.AddHealthChecks();

var app = builder.Build();

// Serve the static OpenAPI spec file
app.UseStaticFiles();

// Map OpenAPI document endpoint (auto-generated)
app.MapOpenApi();

// Map Minimal API endpoints
app.MapPersonEndpoints();
app.MapManagingUnitEndpoints();

// Map MCP Streamable HTTP endpoint
app.MapMcp("/mcp");

// Health check
app.MapHealthChecks("/healthz");

app.Run();

// Make Program accessible for WebApplicationFactory in tests
public partial class Program { }
