@description('Name of the API Management service.')
param name string

@description('Location for the API Management service.')
param location string

@description('Tags to apply.')
param tags object = {}

@description('Publisher email shown on the developer portal.')
param publisherEmail string

@description('Publisher (organization) name.')
param publisherName string

@allowed([
  'BasicV2'
  'StandardV2'
  'Developer'
])
@description('API Management SKU. Basic v2 supports MCP server features.')
param skuName string = 'BasicV2'

@description('Application Insights connection string for the APIM logger.')
@secure()
param appInsightsConnectionString string

@description('Resource ID of the Application Insights component.')
param appInsightsResourceId string

@description('HTTPS root URL of the Workday Container App (hosts the native MCP server at /mcp).')
param workdayBackendUrl string

@description('HTTPS root URL of the Financials Container App (REST + OpenAPI).')
param financialsBackendUrl string

@description('Public-facing path for the imported Financials REST API.')
param financialsApiPath string = 'financials'

@description('Enable OAuth (validate-jwt) termination at the gateway. Requires the Entra app registration issuer/audience.')
param enableJwtValidation bool = false

@description('Expected JWT issuer (e.g., https://login.microsoftonline.com/<tenant-id>/v2.0). Required when enableJwtValidation is true.')
param jwtIssuer string = ''

@description('Expected JWT audience (the protected-resource app/client ID). Required when enableJwtValidation is true.')
param jwtAudience string = ''

// Optional validate-jwt fragment, injected only when OAuth termination is enabled.
var validateJwtSnippet = enableJwtValidation ? '<validate-jwt header-name="Authorization" failed-validation-httpcode="401" failed-validation-error-message="Unauthorized. Access token is missing or invalid."><openid-config url="${jwtIssuer}/.well-known/openid-configuration" /><audiences><audience>${jwtAudience}</audience></audiences></validate-jwt>' : ''

// Policy for the Financials API: optional OAuth termination at the gateway, then
// route to the Financials Container App backend over HTTPS.
var financialsPolicyXml = '<policies>\n  <inbound>\n    <base />${validateJwtSnippet}\n    <set-backend-service backend-id="financials-backend" />\n  </inbound>\n  <backend>\n    <base />\n  </backend>\n  <outbound>\n    <base />\n  </outbound>\n  <on-error>\n    <base />\n  </on-error>\n</policies>'

module apim 'br/public:avm/res/api-management/service:0.11.1' = {
  name: 'apim-service'
  params: {
    name: name
    location: location
    tags: tags
    publisherEmail: publisherEmail
    publisherName: publisherName
    sku: skuName
    skuCapacity: 1
    managedIdentities: {
      systemAssigned: true
    }
    namedValues: [
      {
        name: 'appinsights-connection-string'
        displayName: 'appinsights-connection-string'
        secret: true
        value: appInsightsConnectionString
      }
    ]
    loggers: [
      {
        name: 'appinsights'
        type: 'applicationInsights'
        description: 'Application Insights logger for APIM and MCP traffic.'
        targetResourceId: appInsightsResourceId
        credentials: {
          connectionString: '{{appinsights-connection-string}}'
        }
      }
    ]
    backends: [
      {
        name: 'financials-backend'
        title: 'Financials Container App'
        url: financialsBackendUrl
        protocol: 'http'
      }
      {
        name: 'workday-backend'
        title: 'Workday Container App (native MCP at /mcp)'
        url: workdayBackendUrl
        protocol: 'http'
      }
    ]
    apis: [
      {
        name: 'financials'
        displayName: 'Financials REST API'
        description: 'Clients, matters/engagements, timesheets, and invoices. Exposed as an MCP server post-provision.'
        path: financialsApiPath
        apiType: 'http'
        type: 'http'
        protocols: [
          'https'
        ]
        format: 'openapi+json'
        value: loadTextContent('../apis/financials-openapi.json')
        serviceUrl: financialsBackendUrl
        subscriptionRequired: false
        policies: [
          {
            value: financialsPolicyXml
            format: 'rawxml'
          }
        ]
      }
    ]
    apiDiagnostics: [
      {
        apiName: 'financials'
        name: 'applicationinsights'
        loggerName: 'appinsights'
        alwaysLog: 'allErrors'
        httpCorrelationProtocol: 'W3C'
        // Disable response-body logging so MCP streaming responses are not buffered.
        frontend: {
          response: {
            body: {
              bytes: 0
            }
          }
        }
      }
    ]
  }
}

output name string = apim.outputs.name
output resourceId string = apim.outputs.resourceId
output principalId string = apim.outputs.?systemAssignedMIPrincipalId ?? ''
output gatewayUrl string = 'https://${apim.outputs.name}.azure-api.net'
output financialsApiPath string = financialsApiPath
