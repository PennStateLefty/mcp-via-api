@description('Name of the parent Azure AI Foundry (Cognitive Services) account.')
param accountName string

@description('Name of the Foundry project to create.')
param name string

@description('Location for the project. Must match the parent account.')
param location string

@description('Display name for the project.')
param displayName string

@description('Tags to apply to the project.')
param tags object = {}

resource account 'Microsoft.CognitiveServices/accounts@2025-06-01' existing = {
  name: accountName
}

resource project 'Microsoft.CognitiveServices/accounts/projects@2025-06-01' = {
  parent: account
  name: name
  location: location
  tags: tags
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    displayName: displayName
  }
}

output name string = project.name
output resourceId string = project.id
