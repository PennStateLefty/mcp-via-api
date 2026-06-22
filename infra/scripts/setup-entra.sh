#!/usr/bin/env bash
# -----------------------------------------------------------------------------
# setup-entra.sh
#
# Creates the Entra ID app registrations that secure the APIM MCP gateway with
# OAuth, and wires the resulting IDs back into the azd environment so a
# subsequent `azd provision` turns on validate-jwt at the gateway and OIDC
# sign-in in the chat client.
#
# Two registrations are created:
#
#   1. Protected resource (the API/gateway)
#        - Exposes an Application ID URI: api://<appId>
#        - Defines a delegated scope: mcp.access
#        - APIM validate-jwt checks tokens whose audience == this app and whose
#          issuer == https://login.microsoftonline.com/<tenant>/v2.0
#
#   2. Chat client (confidential web app)
#        - Web platform redirect URI: https://<chat-fqdn>/signin-oidc
#        - Has a client secret (stored back into the chat Container App)
#        - Granted (and admin-consented for) the protected resource's
#          mcp.access scope, so it can acquire a user token for the gateway.
#
# Requirements: az login as a user who can create app registrations and (for the
# automated consent step) grant tenant-wide admin consent.
#
# Usage:
#   az login
#   ./infra/scripts/setup-entra.sh
#   azd provision           # applies enableJwtValidation + jwt issuer/audience
# -----------------------------------------------------------------------------
set -euo pipefail

get() {
  local key="$1"
  local val="${!key:-}"
  if [[ -z "$val" ]] && command -v azd >/dev/null 2>&1; then
    val="$(azd env get-value "$key" 2>/dev/null || true)"
  fi
  echo "$val"
}

set_azd() {
  if command -v azd >/dev/null 2>&1; then
    azd env set "$1" "$2" >/dev/null 2>&1 || true
  fi
}

TENANT_ID="$(az account show --query tenantId -o tsv)"
RESOURCE_GROUP="$(get AZURE_RESOURCE_GROUP)"
CHAT_APP_URL="$(get CHAT_APP_URL)"

RESOURCE_APP_NAME="ps-mcp-gateway-api"
CLIENT_APP_NAME="ps-mcp-chat-client"
SCOPE_NAME="mcp.access"

echo "Tenant: $TENANT_ID"
echo "Chat app URL: ${CHAT_APP_URL:-<not set>}"
echo

# ---------------------------------------------------------------------------
# 1. Protected-resource (gateway) app registration + exposed scope
# ---------------------------------------------------------------------------
echo "Creating protected-resource app '$RESOURCE_APP_NAME'..."
RESOURCE_APP_ID="$(az ad app list --display-name "$RESOURCE_APP_NAME" --query "[0].appId" -o tsv)"
if [[ -z "$RESOURCE_APP_ID" ]]; then
  RESOURCE_APP_ID="$(az ad app create --display-name "$RESOURCE_APP_NAME" --query appId -o tsv)"
fi
echo "  appId: $RESOURCE_APP_ID"

# Set the Application ID URI to api://<appId>.
az ad app update --id "$RESOURCE_APP_ID" --identifier-uris "api://$RESOURCE_APP_ID" >/dev/null

# Define the delegated scope (idempotent: only add if missing).
SCOPE_ID="$(az ad app show --id "$RESOURCE_APP_ID" \
  --query "api.oauth2PermissionScopes[?value=='$SCOPE_NAME'].id | [0]" -o tsv)"
if [[ -z "$SCOPE_ID" ]]; then
  SCOPE_ID="$(uuidgen | tr '[:upper:]' '[:lower:]')"
  cat > /tmp/mcp-scope.json <<JSON
{
  "oauth2PermissionScopes": [
    {
      "id": "$SCOPE_ID",
      "adminConsentDescription": "Allow the application to access the MCP gateway on behalf of the signed-in user.",
      "adminConsentDisplayName": "Access the MCP gateway",
      "userConsentDescription": "Allow the app to access the MCP gateway on your behalf.",
      "userConsentDisplayName": "Access the MCP gateway",
      "value": "$SCOPE_NAME",
      "type": "User",
      "isEnabled": true
    }
  ]
}
JSON
  az ad app update --id "$RESOURCE_APP_ID" --set api=@/tmp/mcp-scope.json >/dev/null
  rm -f /tmp/mcp-scope.json
fi
echo "  scope: api://$RESOURCE_APP_ID/$SCOPE_NAME"

# Ensure a service principal exists for the resource app.
az ad sp show --id "$RESOURCE_APP_ID" >/dev/null 2>&1 || az ad sp create --id "$RESOURCE_APP_ID" >/dev/null

# ---------------------------------------------------------------------------
# 2. Chat confidential client app registration
# ---------------------------------------------------------------------------
echo
echo "Creating chat client app '$CLIENT_APP_NAME'..."
CLIENT_APP_ID="$(az ad app list --display-name "$CLIENT_APP_NAME" --query "[0].appId" -o tsv)"
if [[ -z "$CLIENT_APP_ID" ]]; then
  CLIENT_APP_ID="$(az ad app create --display-name "$CLIENT_APP_NAME" --query appId -o tsv)"
fi
echo "  appId: $CLIENT_APP_ID"

if [[ -n "$CHAT_APP_URL" ]]; then
  REDIRECT_URI="${CHAT_APP_URL%/}/signin-oidc"
  az ad app update --id "$CLIENT_APP_ID" \
    --web-redirect-uris "$REDIRECT_URI" "http://localhost:5280/signin-oidc" >/dev/null
  echo "  redirect: $REDIRECT_URI"
fi

# Grant the chat client the protected resource's delegated scope.
az ad app permission add --id "$CLIENT_APP_ID" \
  --api "$RESOURCE_APP_ID" \
  --api-permissions "$SCOPE_ID=Scope" >/dev/null 2>&1 || true

echo "  granting admin consent..."
az ad app permission admin-consent --id "$CLIENT_APP_ID" >/dev/null 2>&1 \
  || echo "  WARNING: admin consent failed; grant it manually in the Entra portal."

# Create a client secret and store it in the chat Container App.
echo "  creating client secret..."
CLIENT_SECRET="$(az ad app credential reset --id "$CLIENT_APP_ID" \
  --display-name "chat-oidc" --years 1 --query password -o tsv)"

CHAT_APP_NAME="$(az containerapp list -g "$RESOURCE_GROUP" \
  --query "[?tags.\"azd-service-name\"=='chat'].name | [0]" -o tsv 2>/dev/null || true)"
if [[ -n "$CHAT_APP_NAME" ]]; then
  az containerapp secret set -g "$RESOURCE_GROUP" -n "$CHAT_APP_NAME" \
    --secrets "aad-client-secret=${CLIENT_SECRET}" >/dev/null
  az containerapp update -g "$RESOURCE_GROUP" -n "$CHAT_APP_NAME" --set-env-vars \
    "ENABLE_AUTH=true" \
    "AzureAd__Instance=https://login.microsoftonline.com/" \
    "AzureAd__TenantId=${TENANT_ID}" \
    "AzureAd__ClientId=${CLIENT_APP_ID}" \
    "AzureAd__ClientSecret=secretref:aad-client-secret" \
    "AzureAd__CallbackPath=/signin-oidc" \
    "DownstreamApi__Scopes=api://${RESOURCE_APP_ID}/${SCOPE_NAME}" >/dev/null
  echo "  chat app '${CHAT_APP_NAME}' configured for OIDC + OAuth flow-through."
fi

# ---------------------------------------------------------------------------
# 3. Wire APIM validate-jwt parameters into the azd environment
# ---------------------------------------------------------------------------
set_azd ENABLE_JWT_VALIDATION true
set_azd JWT_ISSUER "https://login.microsoftonline.com/${TENANT_ID}/v2.0"
set_azd JWT_AUDIENCE "$RESOURCE_APP_ID"

echo
echo "Done. Entra registrations created and wired."
echo "  Protected resource : $RESOURCE_APP_ID (api://$RESOURCE_APP_ID/$SCOPE_NAME)"
echo "  Chat client        : $CLIENT_APP_ID"
echo
echo "Next: run 'azd provision' to enable validate-jwt at the APIM gateway,"
echo "then browse the chat app and sign in to exercise the OAuth flow-through."
