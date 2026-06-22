#!/usr/bin/env bash
# -----------------------------------------------------------------------------
# configure-mcp.sh
#
# Creates the two demo MCP servers in API Management AFTER `azd provision` /
# `azd deploy` has provisioned the gateway and deployed the backends.
#
#   1. workday-mcp     -> passthrough to the Workday Container App's native MCP
#                         server (Streamable HTTP, protocol 2025-06-18).
#                         Modeled as an APIM API with `type: mcp` whose
#                         serviceUrl points at the backend and whose single
#                         streamable endpoint maps to `/mcp`.
#
#   2. financials-mcp  -> generated from the imported Financials REST API.
#                         Modeled as an APIM API with `type: mcp`; each REST
#                         operation is registered as an MCP `tool` that points
#                         back at the source operation
#                         (/apis/financials/operations/{operationId}).
#
# In API Management an "MCP server" is an `apis` resource with `type: mcp`
# (GA schema, api-version 2025-09-01-preview). Tools are child resources of
# that API. This replaced the earlier preview `mcpServers` resource type.
#
# Usage:
#   az login
#   azd env get-values        # confirm outputs are present
#   ./infra/scripts/configure-mcp.sh
# -----------------------------------------------------------------------------
set -euo pipefail

API_VERSION="2025-09-01-preview"

# Pull values from the azd environment (falls back to existing env vars).
get() {
  local key="$1"
  local val="${!key:-}"
  if [[ -z "$val" ]] && command -v azd >/dev/null 2>&1; then
    val="$(azd env get-value "$key" 2>/dev/null || true)"
  fi
  echo "$val"
}

SUBSCRIPTION_ID="$(get AZURE_SUBSCRIPTION_ID)"
RESOURCE_GROUP="$(get AZURE_RESOURCE_GROUP)"
APIM_NAME="$(get APIM_NAME)"
FINANCIALS_API_PATH="$(get APIM_FINANCIALS_API_PATH)"
WORKDAY_MCP_BACKEND_URL="$(get WORKDAY_MCP_BACKEND_URL)"
WORKDAY_APP_URL="$(get WORKDAY_APP_URL)"

if [[ -z "$SUBSCRIPTION_ID" ]]; then
  SUBSCRIPTION_ID="$(az account show --query id -o tsv)"
fi

if [[ -z "$RESOURCE_GROUP" || -z "$APIM_NAME" ]]; then
  echo "ERROR: AZURE_RESOURCE_GROUP and APIM_NAME must be set (run 'azd provision' first)." >&2
  exit 1
fi

# Derive the Workday MCP backend base + endpoint path.
# WORKDAY_MCP_BACKEND_URL looks like https://<app>/mcp ; split into base + path.
if [[ -z "$WORKDAY_APP_URL" && -n "$WORKDAY_MCP_BACKEND_URL" ]]; then
  WORKDAY_APP_URL="${WORKDAY_MCP_BACKEND_URL%/mcp}"
fi
WORKDAY_MCP_PATH="/mcp"

BASE="https://management.azure.com/subscriptions/${SUBSCRIPTION_ID}/resourceGroups/${RESOURCE_GROUP}/providers/Microsoft.ApiManagement/service/${APIM_NAME}"
FINANCIALS_SOURCE_API_ID="${BASE}/apis/${FINANCIALS_API_PATH:-financials}"

echo "Subscription : ${SUBSCRIPTION_ID}"
echo "Resource grp : ${RESOURCE_GROUP}"
echo "APIM service : ${APIM_NAME}"
echo "Workday base : ${WORKDAY_APP_URL}"
echo "Workday MCP  : ${WORKDAY_APP_URL}${WORKDAY_MCP_PATH}"
echo "Financials   : ${FINANCIALS_SOURCE_API_ID}"
echo

# -----------------------------------------------------------------------------
# 1. Workday passthrough MCP server (front an existing external MCP server).
#    type: mcp + backendId (APIM backend) + streamable endpoint -> /mcp
#    NOTE: the live APIM contract requires `backendId` (not `serviceUrl`) for a
#    passthrough MCP API, and `endpoints` is an object keyed by endpoint name.
# -----------------------------------------------------------------------------
WORKDAY_BACKEND_ID="${WORKDAY_BACKEND_ID:-workday-backend}"
echo "Creating MCP server 'workday-mcp' (passthrough to native MCP)..."
az rest --method put \
  --url "${BASE}/apis/workday-mcp?api-version=${API_VERSION}" \
  --headers "Content-Type=application/json" \
  --body "$(cat <<JSON
{
  "properties": {
    "type": "mcp",
    "displayName": "Workday MCP",
    "description": "Passthrough to the Workday Container App native MCP server (Streamable HTTP).",
    "path": "workday-mcp",
    "protocols": ["https"],
    "backendId": "${WORKDAY_BACKEND_ID}",
    "mcpProperties": {
      "transportType": "streamable",
      "endpoints": {
        "mcp": { "uriTemplate": "${WORKDAY_MCP_PATH}" }
      }
    }
  }
}
JSON
)"
echo "  workday-mcp created."
echo

# -----------------------------------------------------------------------------
# 2. Financials REST-as-MCP server (generated from the imported REST API).
#    a) Create the MCP-type API shell.
#    b) Register each source operation as an MCP tool.
# -----------------------------------------------------------------------------
echo "Creating MCP server 'financials-mcp' (REST-as-MCP shell)..."
# The live APIM contract requires either backendId or tools at creation time.
# Tools are child resources (created below), so seed the shell with the
# financials backend (the same backend the source REST operations route to).
FINANCIALS_BACKEND_ID="${FINANCIALS_BACKEND_ID:-financials-backend}"
az rest --method put \
  --url "${BASE}/apis/financials-mcp?api-version=${API_VERSION}" \
  --headers "Content-Type=application/json" \
  --body "$(cat <<JSON
{
  "properties": {
    "type": "mcp",
    "displayName": "Financials MCP",
    "description": "Financials REST API operations exposed as MCP tools.",
    "path": "financials-mcp",
    "protocols": ["https"],
    "backendId": "${FINANCIALS_BACKEND_ID}"
  }
}
JSON
)"
echo "  financials-mcp shell created."
echo

echo "Registering Financials operations as MCP tools..."
# toolId : sourceOperationName : human description
TOOLS=(
  "get-all-clients|GetAllClients|List all clients (firm customers)."
  "get-client|GetClientById|Get a single client by id."
  "get-client-matters|GetMattersByClient|List matters for a client."
  "get-client-invoices|GetInvoicesByClient|List invoices for a client."
  "get-all-matters|GetAllMatters|List all matters (legal matters / engagements)."
  "get-matter|GetMatterById|Get a single matter by id."
  "get-matter-invoices|GetInvoicesByMatter|List invoices for a matter."
  "get-matter-timesheets|GetTimesheetsByMatter|List timesheet entries for a matter."
  "get-all-invoices|GetAllInvoices|List all invoices."
  "get-invoice|GetInvoiceById|Get a single invoice by id."
  "get-all-timesheets|GetAllTimesheets|List all timesheet entries."
  "get-person-timesheets|GetTimesheetsByPerson|List timesheet entries for a person."
)

for entry in "${TOOLS[@]}"; do
  IFS='|' read -r tool_id op_name description <<< "$entry"
  az rest --method put \
    --url "${BASE}/apis/financials-mcp/tools/${tool_id}?api-version=${API_VERSION}" \
    --headers "Content-Type=application/json" \
    --body "$(cat <<JSON
{
  "properties": {
    "displayName": "${tool_id}",
    "description": "${description}",
    "operationId": "${FINANCIALS_SOURCE_API_ID}/operations/${op_name}"
  }
}
JSON
)" >/dev/null
  echo "  + ${tool_id} -> ${op_name}"
done

# After the tools exist, clear the seed backendId so the API becomes a true
# tools-based (REST-as-MCP) server rather than a passthrough. With >=1 tool
# present, the "BackendId or tools must be set" rule is satisfied by the tools.
# (backendId must be JSON null here; an empty string is parsed as a backend name.)
echo
echo "Converting financials-mcp to tools-based (clearing seed backendId)..."
az rest --method patch \
  --url "${BASE}/apis/financials-mcp?api-version=${API_VERSION}" \
  --headers "Content-Type=application/json" \
  --body '{"properties":{"backendId":null}}' >/dev/null
echo "  financials-mcp is now tools-based."

echo
echo "Done. List the MCP servers (apis with type=mcp) with:"
echo "  az rest --method get --url \"${BASE}/apis?api-version=${API_VERSION}\" --query \"value[?properties.type=='mcp'].{name:name, path:properties.path}\" -o table"
echo
echo "MCP server URLs (Streamable HTTP):"
echo "  Workday    : https://${APIM_NAME}.azure-api.net/workday-mcp/mcp"
echo "  Financials : https://${APIM_NAME}.azure-api.net/financials-mcp/mcp"

# -----------------------------------------------------------------------------
# Inject the APIM subscription key into the chat Container App.
#
# The chat client calls the MCP servers through APIM and must present a gateway
# credential (Ocp-Apim-Subscription-Key). We keep this secret out of Bicep/state
# by setting it here, post-provision, as a Container App secret + env var.
# -----------------------------------------------------------------------------
echo
echo "Wiring APIM subscription key into the chat Container App..."
CHAT_APP_NAME="$(az containerapp list -g "$RESOURCE_GROUP" \
  --query "[?tags.\"azd-service-name\"=='chat'].name | [0]" -o tsv 2>/dev/null || true)"

if [[ -n "$CHAT_APP_NAME" ]]; then
  MASTER_KEY="$(az rest --method post \
    --url "${BASE}/subscriptions/master/listSecrets?api-version=${API_VERSION}" \
    --query primaryKey -o tsv)"
  az containerapp secret set -g "$RESOURCE_GROUP" -n "$CHAT_APP_NAME" \
    --secrets "apim-subscription-key=${MASTER_KEY}" >/dev/null
  az containerapp update -g "$RESOURCE_GROUP" -n "$CHAT_APP_NAME" \
    --set-env-vars "APIM_SUBSCRIPTION_KEY=secretref:apim-subscription-key" >/dev/null
  echo "  chat app '${CHAT_APP_NAME}' updated with the APIM subscription key."
else
  echo "  WARNING: chat Container App not found (skipping subscription-key wiring)."
fi
