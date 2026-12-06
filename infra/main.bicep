@description('Azure region for all deployed resources.')
param location string = resourceGroup().location

@description('Short workload prefix used for naming Azure resources.')
@minLength(3)
@maxLength(16)
param namePrefix string = 'entassist'

@description('Deployment environment name (staging or prod).')
@allowed([
  'staging'
  'prod'
])
param environmentName string = 'prod'

@description('Container image tag deployed to Azure Container Apps.')
param imageTag string = 'v5.0.0-cloud-prod'

@description('EF Core persistence provider (Sqlite, SqlServer, or Npgsql).')
@allowed([
  'Sqlite'
  'SqlServer'
  'Npgsql'
])
param persistenceProvider string = 'SqlServer'

@description('Database connection string stored in Key Vault when SqlServer or Npgsql is selected.')
@secure()
param databaseConnectionString string = ''

@description('Microsoft Entra ID authority instance.')
param azureAdInstance string = 'https://login.microsoftonline.com/'

@description('Microsoft Entra ID tenant GUID.')
param azureAdTenantId string

@description('Microsoft Entra ID application client ID.')
param azureAdClientId string

@description('Azure OpenAI resource endpoint URL (optional in simulated demo mode).')
param azureOpenAiEndpoint string = ''

@description('Azure OpenAI chat deployment name.')
param azureOpenAiDeployment string = 'gpt-4o'

@description('Target Azure subscription ID for live ARM VM Compute operations (blank uses simulated mode).')
param azureComputeSubscriptionId string = ''

@description('Default Azure Resource Group for VM Compute operations.')
param azureComputeResourceGroup string = 'rg-enterprise-prod'

var suffix = uniqueString(resourceGroup().id, namePrefix, environmentName)
var acrName = toLower('${namePrefix}${environmentName}acr${take(suffix, 6)}')
var keyVaultName = toLower('${namePrefix}-${environmentName}-kv-${take(suffix, 5)}')
var logAnalyticsName = '${namePrefix}-${environmentName}-law'
var managedEnvName = '${namePrefix}-${environmentName}-cae'
var containerAppName = '${namePrefix}-${environmentName}-app'
var identityName = '${namePrefix}-${environmentName}-mi'

var acrPullRoleDefinitionId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7f951dda-4ed3-4680-a7ca-43fe172d538d')
var keyVaultSecretsUserRoleDefinitionId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')

resource managedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: identityName
  location: location
}

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: logAnalyticsName
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
}

resource acr 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: acrName
  location: location
  sku: {
    name: 'Basic'
  }
  properties: {
    adminUserEnabled: false
    publicNetworkAccess: 'Enabled'
  }
}

resource acrPullRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(acr.id, managedIdentity.id, acrPullRoleDefinitionId)
  scope: acr
  properties: {
    roleDefinitionId: acrPullRoleDefinitionId
    principalId: managedIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 90
    publicNetworkAccess: 'Enabled'
  }
}

resource keyVaultSecretsRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, managedIdentity.id, keyVaultSecretsUserRoleDefinitionId)
  scope: keyVault
  properties: {
    roleDefinitionId: keyVaultSecretsUserRoleDefinitionId
    principalId: managedIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource dbConnectionSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (!empty(databaseConnectionString)) {
  parent: keyVault
  name: 'ConnectionStrings--DefaultConnection'
  properties: {
    value: databaseConnectionString
  }
}

resource containerAppEnv 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: managedEnvName
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalytics.properties.customerId
        sharedKey: logAnalytics.listKeys().primarySharedKey
      }
    }
  }
}

resource containerApp 'Microsoft.App/containerApps@2024-03-01' = {
  name: containerAppName
  location: location
  dependsOn: [
    acrPullRoleAssignment
    keyVaultSecretsRoleAssignment
  ]
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${managedIdentity.id}': {}
    }
  }
  properties: {
    managedEnvironmentId: containerAppEnv.id
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'http'
        allowInsecure: false
      }
      registries: [
        {
          server: acr.properties.loginServer
          identity: managedIdentity.id
        }
      ]
    }
    template: {
      containers: [
        {
          name: 'enterprise-assistant'
          image: '${acr.properties.loginServer}/enterprise-assistant:${imageTag}'
          resources: {
            cpu: json('0.5')
            memory: '1Gi'
          }
          env: [
            {
              name: 'ASPNETCORE_ENVIRONMENT'
              value: 'Production'
            }
            {
              name: 'AZURE_CLIENT_ID'
              value: managedIdentity.properties.clientId
            }
            {
              name: 'KeyVault__VaultUri'
              value: keyVault.properties.vaultUri
            }
            {
              name: 'Persistence__Provider'
              value: persistenceProvider
            }
            {
              name: 'AzureAd__Instance'
              value: azureAdInstance
            }
            {
              name: 'AzureAd__TenantId'
              value: azureAdTenantId
            }
            {
              name: 'AzureAd__ClientId'
              value: azureAdClientId
            }
            {
              name: 'AzureOpenAI__Endpoint'
              value: azureOpenAiEndpoint
            }
            {
              name: 'AzureOpenAI__DeploymentName'
              value: azureOpenAiDeployment
            }
            {
              name: 'AzureOpenAI__UseManagedIdentity'
              value: string(!empty(azureOpenAiEndpoint))
            }
            {
              name: 'AzureCompute__SubscriptionId'
              value: azureComputeSubscriptionId
            }
            {
              name: 'AzureCompute__DefaultResourceGroup'
              value: azureComputeResourceGroup
            }
            {
              name: 'AzureCompute__UseManagedIdentity'
              value: 'true'
            }
          ]
          probes: [
            {
              type: 'Liveness'
              httpGet: {
                path: '/api/health'
                port: 8080
              }
              initialDelaySeconds: 10
              periodSeconds: 30
            }
            {
              type: 'Readiness'
              httpGet: {
                path: '/api/health'
                port: 8080
              }
              initialDelaySeconds: 5
              periodSeconds: 10
            }
          ]
        }
      ]
      scale: {
        minReplicas: 1
        maxReplicas: 3
      }
    }
  }
}

output containerAppFqdn string = containerApp.properties.configuration.ingress.fqdn
output acrLoginServer string = acr.properties.loginServer
output keyVaultUri string = keyVault.properties.vaultUri
output managedIdentityClientId string = managedIdentity.properties.clientId
