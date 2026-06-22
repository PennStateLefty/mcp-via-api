# Professional Services MCP Demo

A .NET 10 demo that showcases the **Model Context Protocol (MCP) capabilities of Azure API Management (Basic v2)** for professional-services firms. It hosts relationally-consistent mock HR and financial data for either a **legal** firm or a **tax/advisory/audit** firm, fronts it with two MCP servers on an APIM gateway (using two different patterns), and ships a Blazor chat client that drives Azure AI Foundry (`gpt-5.1`) with those MCP servers as remote tools.

## What it demonstrates

- **Two ways to expose MCP through APIM**
  - **Passthrough** — the Workday service is a *native* MCP server (Streamable HTTP); APIM fronts it directly.
  - **REST-as-MCP** — the Financials service is plain REST + OpenAPI; APIM *generates* an MCP server from its operations.
- **Relationally-consistent mock data** shared by both services (people → matters → timesheets → invoices reconcile), selectable per firm type at deploy time.
- **Passwordless, key-free identity** — one user-assigned managed identity (UMI) per app; APIM uses its own identity to reach backends; Foundry has local auth disabled.
- **End-to-end OAuth (optional)** — APIM terminates OAuth via `validate-jwt`; the chat app signs the user in (OIDC) and forwards the token through Foundry's MCP tool calls.
- **Distributed tracing** — OpenTelemetry from chat → APIM → backends into a single Application Insights Application Map.
- **An LLM chat client** — Blazor app using Foundry `gpt-5.1` (Responses API) with remote MCP tools.

## Architecture

```
User ─ OIDC login (Entra) ─▶ Blazor Chat App (ACA, UMI)
                                  │  Foundry data-plane via UMI (keyless)
                                  ▼
                       Azure AI Foundry — gpt-5.1
                                  │  remote MCP tool calls (subscription key [+ user token])
                                  ▼
                       APIM (Basic v2, optional validate-jwt)
                          ├─ workday-mcp     (passthrough)  ──MI──▶ ACA: Workday    (/mcp + REST)
                          └─ financials-mcp  (REST-as-MCP)  ──MI──▶ ACA: Financials (REST + OpenAPI)

Telemetry: Chat + Workday + Financials (OTel) + APIM (AI logger) ─▶ Application Insights
Shared:    ACR (UMIs have AcrPull), ACA Environment, Log Analytics, Foundry resource + project
```

## Projects

| Path | Description |
|------|-------------|
| `src/Shared.SeedData` | Deterministic, firm-aware seed data (single source of truth for both services). |
| `src/MockWorkdayApi` | HR service — REST + **native MCP** server (Streamable HTTP at `/mcp`). |
| `src/MockFinancialsApi` | Financials service — REST + OpenAPI 3.1 (clients, matters, timesheets, invoices). |
| `src/ChatApp` | Blazor chat client — Foundry `gpt-5.1` Responses API with remote MCP tools. |
| `tests/*` | xUnit suites: seed invariants, services, endpoints, MCP tools (68 tests). |
| `infra/` | Bicep IaC (AVM modules), APIM module, OpenAPI spec, post-provision scripts. |

## Firm switch

The dataset flavor is chosen at deploy time with the `FIRM_TYPE` azd environment variable; all services read the same value so data stays consistent.

| `FIRM_TYPE` | Titles | Groups / service lines | Work item |
|-------------|--------|------------------------|-----------|
| `legal` (default) | Partner / Counsel / Senior Associate / Associate / Paralegal | Litigation, Corporate/M&A, IP, Real Estate, Employment | *Matters* |
| `advisory` | Partner / Director / Senior Manager / Manager / Senior Associate / Associate | Audit, Tax, Advisory, Risk | *Engagements* |

```sh
azd env set FIRM_TYPE advisory   # then re-provision / re-deploy
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Azure Developer CLI (azd)](https://learn.microsoft.com/azure/developer/azure-developer-cli/install-azd)
- Azure CLI (`az`) logged in to the target subscription
- A subscription region with `gpt-5.1` capacity (the demo was deployed in **Sweden Central**)

## Deploy

> APIM Basic v2 provisioning can take a while on first creation. The Container Apps
> bootstrap with a placeholder image and are swapped during `azd deploy`.

```sh
azd env new <env-name>
azd env set AZURE_LOCATION swedencentral
azd env set FIRM_TYPE legal

# 1) Provision infra (incl. ACR, ACA, Foundry, APIM)
azd provision

# 2) Build & push the three container images, swap them into the ACA apps
azd deploy

# 3) Create the two MCP servers in APIM and inject the gateway key into the chat app
./infra/scripts/configure-mcp.sh
```

When it finishes, `azd env get-values` exposes the live URLs:

| Output | Meaning |
|--------|---------|
| `CHAT_APP_URL` | Blazor chat client |
| `APIM_GATEWAY_URL` | APIM gateway base URL |
| `WORKDAY_APP_URL` / `FINANCIALS_APP_URL` | Backend Container Apps |
| `AZURE_AI_FOUNDRY_ENDPOINT` | Foundry account endpoint |

MCP server endpoints (Streamable HTTP), require `Ocp-Apim-Subscription-Key`:

```
<APIM_GATEWAY_URL>/workday-mcp/mcp
<APIM_GATEWAY_URL>/financials-mcp/mcp
```

> **The two MCP servers are created by `configure-mcp.sh`, not by Bicep**, because
> APIM models an MCP server as an `apis` resource with `type: mcp` (GA api-version
> `2025-09-01-preview`) whose tools are child resources. Re-run the script after any
> `azd provision` that recreates the imported Financials API.

## Optional: OAuth termination at the gateway

By default the gateway is secured with a subscription key only (`enableJwtValidation=false`,
chat `ENABLE_AUTH=false`) so the demo runs without any Entra setup. To demonstrate the full
OAuth flow (APIM `validate-jwt` + chat OIDC sign-in + user-token flow-through):

```sh
./infra/scripts/setup-entra.sh   # creates the gateway + chat app registrations, grants consent,
                                 # wires the chat app for OIDC, and sets the azd JWT_* vars
azd provision                    # turns on validate-jwt at APIM
```

This creates two app registrations: a **protected-resource** app (exposes `api://<id>/mcp.access`)
and a **chat confidential client** (redirect `https://<chat>/signin-oidc`, granted the scope).
The chat app then signs the user in, acquires a token for the gateway scope, and forwards it as
`Authorization: Bearer` on the remote MCP tool calls; APIM validates it before reaching the backends.

## Run locally

```sh
# Workday (native MCP at /mcp)
dotnet run --project src/MockWorkdayApi
# Financials (REST + OpenAPI)
dotnet run --project src/MockFinancialsApi
# Chat app — point at the live Foundry + APIM (uses your az login for Foundry)
AZURE_AI_FOUNDRY_ENDPOINT=... APIM_GATEWAY_URL=... APIM_SUBSCRIPTION_KEY=... \
  dotnet run --project src/ChatApp
```

`FIRM_TYPE` defaults to `legal` locally. See `api-tests.http` for ready-made REST/MCP requests
and `.vscode/mcp.json` to connect VS Code / Copilot to the gateway MCP servers.

## Test

```sh
dotnet test
```

## Identity & security model

- Each Container App has its own **user-assigned managed identity**; all three are granted **AcrPull** on the registry (no admin user, no registry passwords).
- The **chat UMI** is granted **Cognitive Services OpenAI User** on Foundry; Foundry has **local auth disabled**, so all model access is Entra-RBAC only.
- **APIM** uses its system-assigned identity to reach the backends.
- The APIM subscription key is injected into the chat Container App as a **secret** post-provision (never stored in Bicep/state).

## Repository layout

```
├── azure.yaml                         # azd — three containerapp services (remoteBuild)
├── api-tests.http                     # REST + MCP requests (backends + gateway)
├── infra/
│   ├── main.bicep                     # subscription-scope IaC (AVM modules)
│   ├── main.parameters.json           # azd → bicep parameter mapping
│   ├── modules/apim.bicep             # APIM Basic v2, backends, REST import, validate-jwt
│   ├── apis/financials-openapi.json   # OpenAPI imported as the Financials REST API
│   └── scripts/
│       ├── configure-mcp.sh           # creates the two MCP servers + wires chat key
│       └── setup-entra.sh             # optional OAuth app registrations + enablement
├── src/{Shared.SeedData,MockWorkdayApi,MockFinancialsApi,ChatApp}/
└── tests/{Shared.SeedData.Tests,MockWorkdayApi.Tests,MockFinancialsApi.Tests}/
```
