// Soil Nutrient Report: Azure Container Apps footprint.
// One resource group per environment (dev, production), parameters in main.parameters.<env>.json.
// Deployed in two passes by .github/workflows/deploy-azure.yml:
//   1. deployApps=false  -> monitoring, registry, identity, Key Vault, Azure SQL, environment
//   2. deployApps=true   -> the two container apps (multiple-revision mode), pointing at images tagged with the commit sha

targetScope = 'resourceGroup'

@description('Azure region. Defaults to the resource group location.')
param location string = resourceGroup().location

@description('Short lowercase prefix used in resource names.')
@minLength(3)
@maxLength(16)
param baseName string = 'soilreport'

@description('Environment name (dev, production). Used in names and tags.')
@allowed(['dev', 'production'])
param environmentName string

@description('Resource group this environment deploys into. The deploy workflow reads it from the parameter file to pick --resource-group; it must match the group this template is deployed to.')
param resourceGroupName string

@description('Entra group (or user) that administers Azure SQL: display name. Put the deploy service principal in this group so it can apply migrations.')
param sqlEntraAdminLogin string

@description('Object id of the Entra SQL admin.')
param sqlEntraAdminObjectId string

@description('Type of the Entra SQL admin principal.')
@allowed(['Group', 'User', 'Application'])
param sqlEntraAdminType string = 'Group'

@description('Object id of the deploy service principal. Granted AcrPush so the workflow can push the images it built once.')
param deployerPrincipalId string

@description('Revision suffix for the API and web apps, e.g. r<short sha>. Empty lets Azure generate one.')
param revisionSuffix string = ''

@description('Ingress traffic for the API. The workflow passes the current stable revision at 100 and the new one at 0 for a staged release.')
param apiTraffic array = [{ latestRevision: true, weight: 100 }]

@description('Ingress traffic for the web app (same staged-release shape as apiTraffic).')
param webTraffic array = [{ latestRevision: true, weight: 100 }]

@description('Deploy the container apps. False for the first pass that only creates the registry and environment.')
param deployApps bool = true

@description('Full image reference for the API, e.g. <registry>.azurecr.io/soil-api:<sha>. Required when deployApps is true.')
param apiImage string = ''

@description('Full image reference for the web app. Required when deployApps is true.')
param webImage string = ''

@description('Minimum replicas for the web app.')
@minValue(0)
param webMinReplicas int = 1

@description('Minimum replicas for the API. Must be at least 1 so a new revision at 0% traffic is running and can be health-checked before it takes traffic.')
@minValue(1)
param apiMinReplicas int = 1

@secure()
@description('Anthropic API key for the AI report summary. Stored in Key Vault as anthropic-api-key and handed to the API as ANTHROPIC_API_KEY. Empty leaves the feature off: the rest of the app runs and POST /api/reports/explain answers 503.')
param anthropicApiKey string = ''

var suffix = uniqueString(resourceGroup().id)
var tags = { environment: environmentName, resourceGroup: resourceGroupName, app: 'soil-nutrient-report' }
var acrPullRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7f951dda-4ed3-4680-a7ca-43fe172d538d')
var acrPushRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '8311e382-0749-4cb8-b61a-304f252e45ec')
var keyVaultSecretsUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')
var sqlDatabaseName = 'soilreport'
var sqlSecretName = 'sql-connection'
var anthropicSecretName = 'anthropic-api-key'
var anthropicEnabled = !empty(anthropicApiKey)

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: '${baseName}-logs-${suffix}'
  location: location
  tags: tags
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

resource insights 'Microsoft.Insights/components@2020-02-02' = {
  name: '${baseName}-ai-${suffix}'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
  }
}

resource registry 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: '${baseName}acr${suffix}'
  location: location
  sku: { name: 'Basic' }
  properties: {
    adminUserEnabled: false
  }
}

resource pullIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${baseName}-pull-${suffix}'
  location: location
}

// Identity the API runs as: reads the Key Vault secret and signs in to Azure SQL. No password exists anywhere.
resource appIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${baseName}-app-${suffix}'
  location: location
  tags: tags
}

resource acrPush 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(registry.id, deployerPrincipalId, acrPushRoleId)
  scope: registry
  properties: {
    roleDefinitionId: acrPushRoleId
    principalId: deployerPrincipalId
    principalType: 'ServicePrincipal'
  }
}

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: '${take(baseName, 8)}kv${take(suffix, 8)}'
  location: location
  tags: tags
  properties: {
    tenantId: subscription().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
    publicNetworkAccess: 'Enabled'
  }
}

resource keyVaultSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, appIdentity.id, keyVaultSecretsUserRoleId)
  scope: keyVault
  properties: {
    roleDefinitionId: keyVaultSecretsUserRoleId
    principalId: appIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// Entra-only authentication: SQL logins are disabled, so there is no SQL password to leak or rotate.
resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: '${baseName}-sql-${suffix}'
  location: location
  tags: tags
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      login: sqlEntraAdminLogin
      sid: sqlEntraAdminObjectId
      tenantId: subscription().tenantId
      principalType: sqlEntraAdminType
      azureADOnlyAuthentication: true
    }
  }
}

// 0.0.0.0 - 0.0.0.0 is Azure's "allow Azure services" rule. It is not open to the internet, but it does admit any Azure
// tenant's traffic to the public endpoint, so this is a deliberate trade-off: SQL is Entra-only (no SQL logins exist) and the
// API signs in with a managed identity, so reaching the port is not enough to get in. The rule stays because the deploy runner
// must reach SQL to apply migrations. Production path: private endpoint, public access off, migrations as a job inside the VNet.
resource sqlAllowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: { startIpAddress: '0.0.0.0', endIpAddress: '0.0.0.0' }
}

// Serverless, smallest General Purpose size, pauses after an hour idle.
resource sqlDatabase 'Microsoft.Sql/servers/databases@2023-08-01' = {
  parent: sqlServer
  name: sqlDatabaseName
  location: location
  tags: tags
  sku: { name: 'GP_S_Gen5', tier: 'GeneralPurpose', family: 'Gen5', capacity: 1 }
  properties: {
    autoPauseDelay: 60
    minCapacity: json('0.5')
    maxSizeBytes: 34359738368
    zoneRedundant: false
  }
}

resource sqlConnectionSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: sqlSecretName
  properties: {
    value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${sqlDatabaseName};Authentication=Active Directory Managed Identity;User Id=${appIdentity.properties.clientId};Encrypt=True;TrustServerCertificate=False;Connection Timeout=60'
  }
}

// Only written when a key is supplied, so a deployment without one still works (the API then answers 503 on explain).
resource anthropicSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (anthropicEnabled) {
  parent: keyVault
  name: anthropicSecretName
  properties: {
    value: anthropicApiKey
  }
}

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(registry.id, pullIdentity.id, acrPullRoleId)
  scope: registry
  properties: {
    roleDefinitionId: acrPullRoleId
    principalId: pullIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource environment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: '${baseName}-env-${suffix}'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
  }
}

// API: internal ingress only. The web app calls it server-side, so it is never exposed to the internet.
resource api 'Microsoft.App/containerApps@2024-03-01' = if (deployApps) {
  name: '${baseName}-api'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${pullIdentity.id}': {}, '${appIdentity.id}': {} }
  }
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      // Multiple: a new revision starts with the traffic split the workflow passes in (0% for a staged release).
      activeRevisionsMode: 'Multiple'
      ingress: {
        external: false
        targetPort: 8080
        transport: 'auto'
        traffic: apiTraffic
      }
      registries: [
        { server: registry.properties.loginServer, identity: pullIdentity.id }
      ]
      secrets: concat([
        { name: 'appinsights-connection', value: insights.properties.ConnectionString }
        // Key Vault reference, resolved with the app identity. Versionless URI: a rotated secret is picked up by the next revision.
        { name: sqlSecretName, keyVaultUrl: '${keyVault.properties.vaultUri}secrets/${sqlSecretName}', identity: appIdentity.id }
      ], anthropicEnabled ? [
        { name: anthropicSecretName, keyVaultUrl: '${keyVault.properties.vaultUri}secrets/${anthropicSecretName}', identity: appIdentity.id }
      ] : [])
    }
    template: {
      revisionSuffix: empty(revisionSuffix) ? null : revisionSuffix
      containers: [
        {
          name: 'api'
          image: apiImage
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: concat([
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: 'appinsights-connection' }
            { name: 'ConnectionStrings__SoilReport', secretRef: sqlSecretName }
          ], anthropicEnabled ? [
            { name: 'ANTHROPIC_API_KEY', secretRef: anthropicSecretName }
          ] : [])
          probes: [
            { type: 'Liveness', httpGet: { path: '/health', port: 8080 } }
            { type: 'Readiness', httpGet: { path: '/health', port: 8080 } }
          ]
        }
      ]
      scale: { minReplicas: apiMinReplicas, maxReplicas: 2 }
    }
  }
  dependsOn: [acrPull, keyVaultSecretsUser, sqlConnectionSecret, anthropicSecret, sqlDatabase, sqlAllowAzure]
}

// Web: the only public endpoint.
resource web 'Microsoft.App/containerApps@2024-03-01' = if (deployApps) {
  name: '${baseName}-web'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${pullIdentity.id}': {} }
  }
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      activeRevisionsMode: 'Multiple'
      ingress: {
        external: true
        targetPort: 3000
        transport: 'auto'
        traffic: webTraffic
      }
      registries: [
        { server: registry.properties.loginServer, identity: pullIdentity.id }
      ]
    }
    template: {
      revisionSuffix: empty(revisionSuffix) ? null : revisionSuffix
      containers: [
        {
          name: 'web'
          image: webImage
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
          env: [
            { name: 'API_BASE_URL', value: 'https://${api!.properties.configuration.ingress.fqdn}' }
          ]
          probes: [
            { type: 'Liveness', httpGet: { path: '/api/health', port: 3000 } }
            { type: 'Readiness', httpGet: { path: '/api/health', port: 3000 } }
          ]
        }
      ]
      scale: { minReplicas: webMinReplicas, maxReplicas: 2 }
    }
  }
  dependsOn: [acrPull]
}

output registryName string = registry.name
output keyVaultName string = keyVault.name
output sqlServerName string = sqlServer.name
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output sqlDatabaseName string = sqlDatabaseName
output appIdentityName string = appIdentity.name
output apiAppName string = '${baseName}-api'
output webAppName string = '${baseName}-web'
output registryLoginServer string = registry.properties.loginServer
output webUrl string = deployApps ? 'https://${web!.properties.configuration.ingress.fqdn}' : ''
