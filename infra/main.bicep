targetScope = 'subscription'

@minLength(1)
@maxLength(64)
@description('Name of the environment which is used to generate a short unique hash used in all resources.')
param environmentName string

@minLength(1)
@description('Primary location for all resources.')
param location string

@allowed([
  'legal'
  'advisory'
])
@description('Professional-services firm flavor that drives the seeded HR and financial data across all services.')
param firmType string = 'legal'

@description('Model deployment name exposed to the chat client.')
param chatModelDeploymentName string = 'gpt-5.1'

@description('Model version for the chat deployment.')
param chatModelVersion string = '2025-11-13'

@description('Capacity (thousands of tokens-per-minute) for the chat model deployment.')
param chatModelCapacity int = 50

@description('Optional principal (developer/user) object ID granted data-plane access to Foundry for local testing. Leave empty in CI.')
param principalId string = ''

@description('Deploy API Management (Basic v2) as the MCP gateway. APIM provisioning can take 30-45 minutes.')
param deployApim bool = true

@description('Publisher email for the API Management developer portal.')
param apimPublisherEmail string = 'admin@contoso.com'

@description('Publisher (organization) name for API Management.')
param apimPublisherName string = 'Professional Services MCP Demo'

@description('Enable OAuth (validate-jwt) termination at the APIM gateway. Enable after the Entra app registration exists.')
param enableJwtValidation bool = false

@description('Expected JWT issuer for gateway OAuth termination.')
param jwtIssuer string = ''

@description('Expected JWT audience (protected-resource app/client ID) for gateway OAuth termination.')
param jwtAudience string = ''

var abbrs = loadJsonContent('./abbreviations.json')

var tags = {
  'azd-env-name': environmentName
}

var resourceToken = toLower(uniqueString(subscription().id, environmentName, location))

// Placeholder image used to bootstrap the Container Apps; `azd deploy` replaces it
// with the image built and pushed to ACR for each service.
var placeholderImage = 'mcr.microsoft.com/k8se/quickstart:latest'

resource rg 'Microsoft.Resources/resourceGroups@2025-04-01' = {
  name: !empty(environmentName) ? '${abbrs.resourcesResourceGroups}${environmentName}' : '${abbrs.resourcesResourceGroups}mock-workday-api'
  location: location
  tags: tags
}

// ---------------------------------------------------------------------------
// Observability foundation
// ---------------------------------------------------------------------------
module logAnalytics 'br/public:avm/res/operational-insights/workspace:0.15.1' = {
  name: 'log-analytics'
  scope: rg
  params: {
    name: '${abbrs.operationalInsightsWorkspaces}${resourceToken}'
    location: location
    tags: tags
    skuName: 'PerGB2018'
    dataRetention: 30
  }
}

module applicationInsights 'br/public:avm/res/insights/component:0.7.2' = {
  name: 'application-insights'
  scope: rg
  params: {
    name: '${abbrs.insightsComponents}${resourceToken}'
    location: location
    tags: tags
    workspaceResourceId: logAnalytics.outputs.resourceId
    applicationType: 'web'
    kind: 'web'
  }
}

// ---------------------------------------------------------------------------
// User-assigned managed identities (one per app, deterministic RBAC)
// ---------------------------------------------------------------------------
module workdayIdentity 'br/public:avm/res/managed-identity/user-assigned-identity:0.5.0' = {
  name: 'workday-identity'
  scope: rg
  params: {
    name: '${abbrs.managedIdentityUserAssignedIdentities}workday-${resourceToken}'
    location: location
    tags: tags
  }
}

module financialsIdentity 'br/public:avm/res/managed-identity/user-assigned-identity:0.5.0' = {
  name: 'financials-identity'
  scope: rg
  params: {
    name: '${abbrs.managedIdentityUserAssignedIdentities}financials-${resourceToken}'
    location: location
    tags: tags
  }
}

module chatIdentity 'br/public:avm/res/managed-identity/user-assigned-identity:0.5.0' = {
  name: 'chat-identity'
  scope: rg
  params: {
    name: '${abbrs.managedIdentityUserAssignedIdentities}chat-${resourceToken}'
    location: location
    tags: tags
  }
}

// ---------------------------------------------------------------------------
// Container registry (all app identities get AcrPull; no admin user / no keys)
// ---------------------------------------------------------------------------
module containerRegistry 'br/public:avm/res/container-registry/registry:0.9.3' = {
  name: 'container-registry'
  scope: rg
  params: {
    name: '${abbrs.containerRegistryRegistries}${resourceToken}'
    location: location
    tags: tags
    acrSku: 'Basic'
    acrAdminUserEnabled: false
    roleAssignments: [
      {
        principalId: workdayIdentity.outputs.principalId
        roleDefinitionIdOrName: 'AcrPull'
        principalType: 'ServicePrincipal'
      }
      {
        principalId: financialsIdentity.outputs.principalId
        roleDefinitionIdOrName: 'AcrPull'
        principalType: 'ServicePrincipal'
      }
      {
        principalId: chatIdentity.outputs.principalId
        roleDefinitionIdOrName: 'AcrPull'
        principalType: 'ServicePrincipal'
      }
    ]
  }
}

// ---------------------------------------------------------------------------
// Container Apps environment
// ---------------------------------------------------------------------------
module containerAppsEnvironment 'br/public:avm/res/app/managed-environment:0.11.3' = {
  name: 'container-apps-env'
  scope: rg
  params: {
    name: '${abbrs.appManagedEnvironments}${resourceToken}'
    location: location
    tags: tags
    zoneRedundant: false
    publicNetworkAccess: 'Enabled'
  }
}

// ---------------------------------------------------------------------------
// Azure AI Foundry (new Cognitive Services RP) + project + model deployment
// Local auth disabled -> all access via Entra RBAC.
// ---------------------------------------------------------------------------
module foundry 'br/public:avm/res/cognitive-services/account:0.13.2' = {
  name: 'foundry'
  scope: rg
  params: {
    name: '${abbrs.cognitiveServicesAccounts}${resourceToken}'
    location: location
    tags: tags
    kind: 'AIServices'
    sku: 'S0'
    customSubDomainName: '${abbrs.cognitiveServicesAccounts}${resourceToken}'
    allowProjectManagement: true
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
    managedIdentities: {
      systemAssigned: true
    }
    deployments: [
      {
        name: chatModelDeploymentName
        model: {
          format: 'OpenAI'
          name: chatModelDeploymentName
          version: chatModelVersion
        }
        sku: {
          name: 'GlobalStandard'
          capacity: chatModelCapacity
        }
      }
    ]
    roleAssignments: concat(
      [
        {
          principalId: chatIdentity.outputs.principalId
          roleDefinitionIdOrName: 'Cognitive Services OpenAI User'
          principalType: 'ServicePrincipal'
        }
      ],
      empty(principalId) ? [] : [
        {
          principalId: principalId
          roleDefinitionIdOrName: 'Cognitive Services OpenAI User'
          principalType: 'User'
        }
      ]
    )
  }
}

module foundryProject 'modules/foundry-project.bicep' = {
  name: 'foundry-project'
  scope: rg
  params: {
    accountName: foundry.outputs.name
    name: 'ps-demo'
    displayName: 'Professional Services MCP Demo'
    location: location
    tags: tags
  }
}

// ---------------------------------------------------------------------------
// Backend Container Apps (bootstrapped with placeholder image; azd swaps image)
// ---------------------------------------------------------------------------
module workdayApp 'br/public:avm/res/app/container-app:0.19.0' = {
  name: 'workday-app'
  scope: rg
  params: {
    name: '${abbrs.appContainerApps}workday-${resourceToken}'
    location: location
    tags: union(tags, { 'azd-service-name': 'workday' })
    environmentResourceId: containerAppsEnvironment.outputs.resourceId
    ingressExternal: true
    ingressTargetPort: 8080
    ingressTransport: 'auto'
    ingressAllowInsecure: false
    scaleSettings: {
      minReplicas: 1
      maxReplicas: 3
    }
    managedIdentities: {
      userAssignedResourceIds: [
        workdayIdentity.outputs.resourceId
      ]
    }
    registries: [
      {
        server: containerRegistry.outputs.loginServer
        identity: workdayIdentity.outputs.resourceId
      }
    ]
    containers: [
      {
        name: 'workday'
        image: placeholderImage
        resources: {
          cpu: json('0.5')
          memory: '1.0Gi'
        }
        env: [
          {
            name: 'FIRM_TYPE'
            value: firmType
          }
          {
            name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
            value: applicationInsights.outputs.connectionString
          }
        ]
      }
    ]
  }
}

module financialsApp 'br/public:avm/res/app/container-app:0.19.0' = {
  name: 'financials-app'
  scope: rg
  params: {
    name: '${abbrs.appContainerApps}financials-${resourceToken}'
    location: location
    tags: union(tags, { 'azd-service-name': 'financials' })
    environmentResourceId: containerAppsEnvironment.outputs.resourceId
    ingressExternal: true
    ingressTargetPort: 8080
    ingressTransport: 'auto'
    ingressAllowInsecure: false
    scaleSettings: {
      minReplicas: 1
      maxReplicas: 3
    }
    managedIdentities: {
      userAssignedResourceIds: [
        financialsIdentity.outputs.resourceId
      ]
    }
    registries: [
      {
        server: containerRegistry.outputs.loginServer
        identity: financialsIdentity.outputs.resourceId
      }
    ]
    containers: [
      {
        name: 'financials'
        image: placeholderImage
        resources: {
          cpu: json('0.5')
          memory: '1.0Gi'
        }
        env: [
          {
            name: 'FIRM_TYPE'
            value: firmType
          }
          {
            name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
            value: applicationInsights.outputs.connectionString
          }
        ]
      }
    ]
  }
}

// ---------------------------------------------------------------------------
// API Management (Basic v2) — MCP gateway. The two MCP servers (Workday
// passthrough + Financials REST-as-MCP) are created post-provision; see
// infra/scripts/configure-mcp.sh and the README.
// ---------------------------------------------------------------------------
module apimGateway 'modules/apim.bicep' = if (deployApim) {
  name: 'apim-gateway'
  scope: rg
  params: {
    name: '${abbrs.apiManagementService}${resourceToken}'
    location: location
    tags: tags
    publisherEmail: apimPublisherEmail
    publisherName: apimPublisherName
    skuName: 'BasicV2'
    appInsightsConnectionString: applicationInsights.outputs.connectionString
    appInsightsResourceId: applicationInsights.outputs.resourceId
    workdayBackendUrl: 'https://${workdayApp.outputs.fqdn}'
    financialsBackendUrl: 'https://${financialsApp.outputs.fqdn}'
    enableJwtValidation: enableJwtValidation
    jwtIssuer: jwtIssuer
    jwtAudience: jwtAudience
  }
}

// ---------------------------------------------------------------------------
// Chat client Container App (Blazor). Drives Foundry gpt-5.1 (Responses API)
// with remote MCP tools pointing at the two APIM MCP servers. Foundry data-plane
// access is keyless via its user-assigned identity. The APIM subscription key is
// injected post-provision by infra/scripts/configure-mcp.sh (kept out of state).
// ---------------------------------------------------------------------------
module chatApp 'br/public:avm/res/app/container-app:0.19.0' = {
  name: 'chat-app'
  scope: rg
  params: {
    name: '${abbrs.appContainerApps}chat-${resourceToken}'
    location: location
    tags: union(tags, { 'azd-service-name': 'chat' })
    environmentResourceId: containerAppsEnvironment.outputs.resourceId
    ingressExternal: true
    ingressTargetPort: 8080
    ingressTransport: 'auto'
    ingressAllowInsecure: false
    scaleSettings: {
      minReplicas: 1
      maxReplicas: 3
    }
    managedIdentities: {
      userAssignedResourceIds: [
        chatIdentity.outputs.resourceId
      ]
    }
    registries: [
      {
        server: containerRegistry.outputs.loginServer
        identity: chatIdentity.outputs.resourceId
      }
    ]
    containers: [
      {
        name: 'chat'
        image: placeholderImage
        resources: {
          cpu: json('0.5')
          memory: '1.0Gi'
        }
        env: [
          {
            name: 'FIRM_TYPE'
            value: firmType
          }
          {
            name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
            value: applicationInsights.outputs.connectionString
          }
          {
            name: 'AZURE_AI_FOUNDRY_ENDPOINT'
            value: foundry.outputs.endpoint
          }
          {
            name: 'AZURE_AI_CHAT_DEPLOYMENT_NAME'
            value: chatModelDeploymentName
          }
          {
            name: 'APIM_GATEWAY_URL'
            value: deployApim ? apimGateway!.outputs.gatewayUrl : ''
          }
          {
            name: 'WORKDAY_MCP_PATH'
            value: 'workday-mcp/mcp'
          }
          {
            name: 'FINANCIALS_MCP_PATH'
            value: 'financials-mcp/mcp'
          }
          {
            name: 'ENABLE_AUTH'
            value: 'false'
          }
          // Pins DefaultAzureCredential to this app's user-assigned identity.
          {
            name: 'AZURE_CLIENT_ID'
            value: chatIdentity.outputs.clientId
          }
        ]
      }
    ]
  }
}

// ---------------------------------------------------------------------------
// Outputs (consumed by azd and downstream tooling)
// ---------------------------------------------------------------------------
output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = tenant().tenantId
output AZURE_RESOURCE_GROUP string = rg.name

output AZURE_CONTAINER_REGISTRY_ENDPOINT string = containerRegistry.outputs.loginServer
output AZURE_CONTAINER_REGISTRY_NAME string = containerRegistry.outputs.name
output AZURE_CONTAINER_APPS_ENVIRONMENT_ID string = containerAppsEnvironment.outputs.resourceId

output FIRM_TYPE string = firmType

output WORKDAY_APP_URL string = 'https://${workdayApp.outputs.fqdn}'
output FINANCIALS_APP_URL string = 'https://${financialsApp.outputs.fqdn}'
output CHAT_APP_URL string = 'https://${chatApp.outputs.fqdn}'

output AZURE_AI_FOUNDRY_ENDPOINT string = foundry.outputs.endpoint
output AZURE_AI_FOUNDRY_NAME string = foundry.outputs.name
output AZURE_AI_CHAT_DEPLOYMENT_NAME string = chatModelDeploymentName

output APPLICATIONINSIGHTS_CONNECTION_STRING string = applicationInsights.outputs.connectionString

output APIM_DEPLOYED bool = deployApim
output APIM_GATEWAY_URL string = deployApim ? apimGateway!.outputs.gatewayUrl : ''
output APIM_NAME string = deployApim ? apimGateway!.outputs.name : ''
output APIM_FINANCIALS_API_PATH string = deployApim ? apimGateway!.outputs.financialsApiPath : ''
output WORKDAY_MCP_BACKEND_URL string = 'https://${workdayApp.outputs.fqdn}/mcp'
