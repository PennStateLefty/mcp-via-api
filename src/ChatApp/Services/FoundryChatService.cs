using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Core;

namespace ChatApp.Services;

/// <summary>
/// Drives Azure AI Foundry's Responses API (gpt-5.1) with two <b>remote MCP tools</b>
/// pointing at the APIM gateway: the Workday MCP server (native passthrough) and the
/// Financials MCP server (REST-as-MCP). The model decides which tools to call; APIM
/// fronts the Container App backends.
///
/// Auth model:
/// - Data-plane access to Foundry is keyless via <see cref="TokenCredential"/>
///   (the chat app's user-assigned managed identity in Azure; az login locally).
/// - Each MCP tool call carries the APIM subscription key as the gateway credential,
///   and — when OAuth flow-through is enabled — the signed-in user's bearer token.
/// </summary>
public sealed class FoundryChatService
{
    private static readonly string[] FoundryScopes = ["https://cognitiveservices.azure.com/.default"];

    private readonly HttpClient _http;
    private readonly ChatOptions _options;
    private readonly TokenCredential _credential;
    private readonly ILogger<FoundryChatService> _logger;

    public FoundryChatService(
        HttpClient http,
        ChatOptions options,
        TokenCredential credential,
        ILogger<FoundryChatService> logger)
    {
        _http = http;
        _options = options;
        _credential = credential;
        _logger = logger;
    }

    public async Task<ChatTurnResult> SendAsync(
        string userMessage,
        string? previousResponseId,
        string? userAccessToken,
        CancellationToken ct = default)
    {
        var mcpHeaders = new JsonObject
        {
            ["Ocp-Apim-Subscription-Key"] = _options.ApimSubscriptionKey,
        };
        // OAuth flow-through: forward the user's token so APIM (validate-jwt) can
        // authorize on the caller's behalf when JWT validation is enabled.
        if (_options.EnableAuth && !string.IsNullOrEmpty(userAccessToken))
        {
            mcpHeaders["Authorization"] = $"Bearer {userAccessToken}";
        }

        var tools = new JsonArray
        {
            McpTool("workday", _options.WorkdayMcpUrl, mcpHeaders),
            McpTool("financials", _options.FinancialsMcpUrl, (JsonObject)mcpHeaders.DeepClone()),
        };

        var body = new JsonObject
        {
            ["model"] = _options.ChatDeployment,
            ["input"] = userMessage,
            ["tools"] = tools,
            ["tool_choice"] = "auto",
        };
        if (!string.IsNullOrEmpty(previousResponseId))
        {
            body["previous_response_id"] = previousResponseId;
        }

        var token = await _credential.GetTokenAsync(new TokenRequestContext(FoundryScopes), ct);

        var requestUri = $"{_options.FoundryEndpoint.TrimEnd('/')}/openai/v1/responses?api-version=preview";
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        var payload = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Foundry Responses API failed ({Status}): {Body}", response.StatusCode, payload);
            throw new InvalidOperationException(
                $"The model service returned {(int)response.StatusCode}. {ExtractError(payload)}");
        }

        return ParseResult(payload);
    }

    private static JsonObject McpTool(string label, string url, JsonNode headers) => new()
    {
        ["type"] = "mcp",
        ["server_label"] = label,
        ["server_url"] = url,
        ["require_approval"] = "never",
        ["headers"] = headers,
    };

    private static ChatTurnResult ParseResult(string payload)
    {
        var root = JsonNode.Parse(payload)!.AsObject();
        var responseId = root["id"]?.GetValue<string>();

        var text = new StringBuilder();
        var toolCalls = new List<ToolCallInfo>();

        if (root["output"] is JsonArray output)
        {
            foreach (var item in output)
            {
                var type = item?["type"]?.GetValue<string>();
                switch (type)
                {
                    case "message":
                        foreach (var part in item!["content"]?.AsArray() ?? [])
                        {
                            if (part?["type"]?.GetValue<string>() == "output_text")
                            {
                                text.Append(part["text"]?.GetValue<string>());
                            }
                        }
                        break;
                    case "mcp_call":
                        toolCalls.Add(new ToolCallInfo(
                            Server: item!["server_label"]?.GetValue<string>() ?? "mcp",
                            Tool: item["name"]?.GetValue<string>() ?? "(tool)",
                            Arguments: item["arguments"]?.GetValue<string>()));
                        break;
                }
            }
        }

        return new ChatTurnResult(responseId, text.ToString(), toolCalls);
    }

    private static string ExtractError(string payload)
    {
        try
        {
            var node = JsonNode.Parse(payload);
            return node?["error"]?["message"]?.GetValue<string>() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }
}

public sealed record ChatTurnResult(string? ResponseId, string AssistantText, IReadOnlyList<ToolCallInfo> ToolCalls);

public sealed record ToolCallInfo(string Server, string Tool, string? Arguments);
