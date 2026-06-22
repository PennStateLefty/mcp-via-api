namespace ChatApp.Services;

/// <summary>
/// Strongly-typed configuration for the chat client. Values are injected as
/// environment variables in Azure (see infra/main.bicep) and read from
/// appsettings/user-secrets locally.
/// </summary>
public sealed class ChatOptions
{
    /// <summary>Azure AI Foundry account endpoint, e.g. https://aoai-xxxx.cognitiveservices.azure.com.</summary>
    public string FoundryEndpoint { get; set; } = string.Empty;

    /// <summary>Model deployment name (e.g. gpt-5.1).</summary>
    public string ChatDeployment { get; set; } = "gpt-5.1";

    /// <summary>APIM gateway base URL, e.g. https://apim-xxxx.azure-api.net.</summary>
    public string ApimGatewayUrl { get; set; } = string.Empty;

    /// <summary>APIM subscription key used as the gateway credential for MCP tool calls.</summary>
    public string ApimSubscriptionKey { get; set; } = string.Empty;

    /// <summary>Relative path of the Workday MCP server on APIM (passthrough pattern).</summary>
    public string WorkdayMcpPath { get; set; } = "workday-mcp/mcp";

    /// <summary>Relative path of the Financials MCP server on APIM (REST-as-MCP pattern).</summary>
    public string FinancialsMcpPath { get; set; } = "financials-mcp/mcp";

    /// <summary>Firm flavor (legal | advisory) — surfaced in the UI for context.</summary>
    public string FirmType { get; set; } = "legal";

    /// <summary>
    /// When true the app requires Entra OIDC sign-in and forwards the user's bearer
    /// token to the MCP servers (OAuth flow-through). When false the app is anonymous
    /// and relies solely on the APIM subscription key.
    /// </summary>
    public bool EnableAuth { get; set; }

    public string WorkdayMcpUrl => CombineUrl(ApimGatewayUrl, WorkdayMcpPath);
    public string FinancialsMcpUrl => CombineUrl(ApimGatewayUrl, FinancialsMcpPath);

    private static string CombineUrl(string baseUrl, string path) =>
        $"{baseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
}
