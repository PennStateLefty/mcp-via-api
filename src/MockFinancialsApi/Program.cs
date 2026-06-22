using System.Text.Json.Serialization;
using MockFinancialsApi.Endpoints;
using MockFinancialsApi.Services;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Resources;
using Shared.SeedData;
using Shared.SeedData.Models;

var builder = WebApplication.CreateBuilder(args);

// Resolve the firm flavor (legal | advisory) from configuration and load its shared,
// relationally-consistent dataset. The same FIRM_TYPE drives the Workday service so that
// timesheets and invoices reference valid Workday person and practice-group IDs.
var firmType = FirmProfile.Parse(builder.Configuration["FIRM_TYPE"]);
var seedData = SeedDataProvider.Get(firmType);
builder.Services.AddSingleton<SeedDataSet>(seedData);

builder.Services.AddSingleton<IFinancialsService, FinancialsService>();

// Serialize enums as strings for a friendlier REST/OpenAPI contract.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// OpenAPI 3.1 document generation (consumed by APIM to expose this REST API as an MCP server).
builder.Services.AddOpenApi();

// Full distributed tracing, metrics, and logs via OpenTelemetry exported to Azure Monitor.
// Auto-instruments ASP.NET Core (incoming) and HttpClient (outgoing) with W3C trace-context
// propagation, so traces flow APIM -> this backend and render in the Application Map.
// Enabled only when a connection string is configured (injected in Azure; absent locally/in tests).
if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("mock-financials-api"))
        .UseAzureMonitor();
}

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapOpenApi();

app.MapClientEndpoints();
app.MapMatterEndpoints();
app.MapTimesheetEndpoints();
app.MapInvoiceEndpoints();

app.MapHealthChecks("/healthz");

app.Run();

// Make Program accessible for WebApplicationFactory in tests.
public partial class Program { }
