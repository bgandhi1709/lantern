targetScope = 'resourceGroup'

@description('Environment name. Every name below is derived from it: uat gives lanternuat, id-lantern-uat and so on.')
param environmentName string

@description('Azure SQL for Family data (ADR-0021). One database on the free offer: it pauses when the month\'s free limit runs out instead of billing. The schema is applied by Lantern.Migrator in the release, never by the apps.')
param sql {
  database: string
  autoPauseDelayMinutes: int
}

@description('Client id of the identity that deploys: the SQL server\'s only admin, Entra sign-in only. The release passes the GitHub variable AZURE_CLIENT_ID.')
param sqlAdminClientId string

@description('Blob containers. `workspaces` holds every Child\'s Workspace; `ncert` and `ssc` hold each Board\'s content and its Concept videos and posters, which the API streams. All three are passed to both apps.')
param containers {
  workspaces: string
  ncert: string
  ssc: string
}

@description('Cosmos DB for Board content (spec #204) and Checks (spec #241). `content` is partitioned on `/classKey`, `checks` on `/childId`. Only this template creates them, never the app; the first account in a subscription is free up to 1,000 RU/s and 25 GB, so the two throughputs add up to 1,000.')
param cosmos {
  database: string
  contentContainer: string
  contentThroughput: int
  checksContainer: string
  checksThroughput: int
  @description('How long the API keeps a Family\'s content after its last use (D143).')
  contentKeptMinutes: int
  @description('The most content entries the API keeps for all Families together (D143).')
  contentKeptEntries: int
}

@description('Object id of whoever loads the Board content. Gets the Cosmos DB data contributor role; empty grants no one.')
param loaderPrincipalId string = ''

@description('The Key Vault secrets. bootstrap.sh creates the key that hashes each uid (Lantern holds no Family key, D66) and the CloudAMQP broker URL (D119). This template writes the Communication Services connection string itself, so the key never leaves Azure (ADR-0019).')
param keyVault {
  securityKeySecret: string
  amqpUrlSecret: string
  acsConnectionStringSecret: string
}

@description('The exchange the API publishes actions to, the queue of each subscriber and the parking queue: the names in infra/topology.json, which apply-topology.sh declares on the broker. retryDelaySeconds is how long a failed action waits in its delay queue (the release passes it to apply-topology.sh); retryLimit is how many such waits a Function allows before it parks the action. retryDelaySeconds times retryLimit must stay under actionDoneExpiry.')
param actions {
  exchange: string
  removeWorkspaceQueue: string
  removeFamilyQueue: string
  parkingQueue: string
  retryDelaySeconds: int
  retryLimit: int
}

@description('Size and scale of each Container App. cpu is a string because Bicep has no decimals.')
param apiSize {
  cpu: string
  memory: string
  minReplicas: int
  maxReplicas: int
}

@description('See apiSize.')
param functionsSize {
  cpu: string
  memory: string
  minReplicas: int
  maxReplicas: int
}

@description('Children endpoint calls per caller per minute.')
param childrenPerMinute int

@description('Where Azure keeps the Communication Services data (ADR-0019). The One-time code email goes through it.')
param emailDataLocation string

@description('One-time code limits per Parent: requests per minute and per hour, and code checks per minute (D125).')
param codeLimits {
  requestsPerMinute: int
  requestsPerHour: int
  checksPerMinute: int
}

@description('How long an action may go unsent before the API resends it on start, as a .NET TimeSpan (hh:mm:ss).')
param actionResendAfter string

@description('How long an action the broker confirmed may stay unfinished before the API resends it on start, as a .NET TimeSpan (hh:mm:ss). Longer than actionResendAfter, so a restart does not republish a backlog that is still draining.')
param actionResendConfirmedAfter string

@description('How long a row a subscriber finished stays in the action ledger, as a .NET TimeSpan (hh:mm:ss). Keep it longer than the retry limit of any subscriber, or a late retry finds no row and does nothing.')
param actionDoneExpiry string

@description('Telemetry in Log Analytics: days kept, and the most it may ingest in a day (GB), the guardrail on cost.')
param telemetry {
  retentionDays: int
  dailyCapGb: int
}

@description('Empty placeholder app until the API image exists. The API release sets the image; see keep-running-image.sh.')
param containerImage string = 'mcr.microsoft.com/k8se/quickstart:latest'

@description('Empty placeholder app until the Functions image exists. The API release sets the image; see keep-running-image.sh.')
param functionsImage string = 'mcr.microsoft.com/k8se/quickstart:latest'

@description('Port the image listens on: 80 for the placeholder, 8080 for the .NET SDK container image.')
param containerPort int = 80

@description('Firebase project the API accepts ID tokens from. Not a secret: it is in every token and every mobile app.')
param firebaseProjectId string

var location = resourceGroup().location
var name = 'lantern-${environmentName}'

// Not a secret (it only names the resource), kept as a secret ref like security-key.
var insightsSecret = { name: 'appinsights-connection-string', value: insights.properties.ConnectionString }

// Names both apps read, each from the resource that owns it.
var sharedEnv = [
  { name: 'Storage__WorkspaceContainer', value: containers.workspaces }
  { name: 'Storage__NcertContainer', value: containers.ncert }
  { name: 'Storage__SscContainer', value: containers.ssc }
  {
    name: 'Sql__ConnectionString'
    value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${sql.database};Authentication=Active Directory Managed Identity;User Id=${identity.properties.clientId};Encrypt=True'
  }
]

// Created once by bootstrap.sh with its roles. The template only reads it.
resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: 'id-${name}'
}

// Created once by bootstrap.sh, which also writes the secret and the key named in keyVault. The template only reads it.
resource vault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: 'kv-${name}'
}

var amqpUrlSecret = {
  name: 'amqp-url'
  keyVaultUrl: '${vault.properties.vaultUri}secrets/${keyVault.amqpUrlSecret}'
  identity: identity.id
}

resource emailService 'Microsoft.Communication/emailServices@2023-04-01' = {
  name: 'email-${name}'
  location: 'global'
  properties: {
    dataLocation: emailDataLocation
  }
}

resource emailDomain 'Microsoft.Communication/emailServices/domains@2023-04-01' = {
  parent: emailService
  name: 'AzureManagedDomain'
  location: 'global'
  properties: {
    domainManagement: 'AzureManaged'
  }
}

resource communication 'Microsoft.Communication/communicationServices@2023-04-01' = {
  name: 'acs-${name}'
  location: 'global'
  properties: {
    dataLocation: emailDataLocation
    linkedDomains: [emailDomain.id]
  }
}

resource acsConnectionString 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: vault
  name: keyVault.acsConnectionStringSecret
  properties: {
    value: communication.listKeys().primaryConnectionString
    contentType: 'acs-connection-string'
  }
}

var acsSecret = {
  name: 'acs-connection-string'
  keyVaultUrl: '${vault.properties.vaultUri}secrets/${keyVault.acsConnectionStringSecret}'
  identity: identity.id
}

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'log-${name}'
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: telemetry.retentionDays
    workspaceCapping: {
      dailyQuotaGb: telemetry.dailyCapGb
    }
  }
}

// Workspace-based, so telemetry lands in the one workspace above. Ingestion signs in with the managed identity
// (Monitoring Metrics Publisher, granted by bootstrap.sh), so no key can send telemetry.
resource insights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-${name}'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
    DisableLocalAuth: true
  }
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: 'lantern${environmentName}'
  location: location
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    minimumTlsVersion: 'TLS1_2'
    allowBlobPublicAccess: false
    // Callers sign in with a managed identity, so no key or connection string exists.
    allowSharedKeyAccess: false
  }

  resource blobService 'blobServices' = {
    name: 'default'

    properties: {
      // A deleted Child's files must really go (ADR-0003), so no soft-deleted or versioned copy is kept.
      deleteRetentionPolicy: {
        enabled: false
      }
      containerDeleteRetentionPolicy: {
        enabled: false
      }
      isVersioningEnabled: false
    }

    // One Workspace per Child, with a folder per Class: {familyId}/{childId}/{class}/.
    resource workspaceContainer 'containers' = {
      name: containers.workspaces
      properties: {
        publicAccess: 'None'
      }
    }

    resource ncertContainer 'containers' = {
      name: containers.ncert
      properties: {
        publicAccess: 'None'
      }
    }

    resource sscContainer 'containers' = {
      name: containers.ssc
      properties: {
        publicAccess: 'None'
      }
    }
  }
}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: 'sql-${name}'
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      principalType: 'Application'
      login: 'lantern-deploy'
      sid: sqlAdminClientId
      tenantId: tenant().tenantId
    }
  }

  resource azureServices 'firewallRules' = {
    name: 'AllowAllWindowsAzureIps'
    properties: {
      startIpAddress: '0.0.0.0'
      endIpAddress: '0.0.0.0'
    }
  }

  resource database 'databases' = {
    name: sql.database
    location: location
    sku: {
      name: 'GP_S_Gen5'
      tier: 'GeneralPurpose'
      family: 'Gen5'
      capacity: 2
    }
    properties: {
      useFreeLimit: true
      freeLimitExhaustionBehavior: 'AutoPause'
      autoPauseDelay: sql.autoPauseDelayMinutes
      minCapacity: json('0.5')
      maxSizeBytes: 34359738368
    }
  }
}

resource cosmosAccount 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' = {
  name: 'cosmos-${name}'
  location: location
  kind: 'GlobalDocumentDB'
  properties: {
    databaseAccountOfferType: 'Standard'
    enableFreeTier: true
    disableLocalAuth: true
    consistencyPolicy: {
      defaultConsistencyLevel: 'Session'
    }
    locations: [
      {
        locationName: location
        failoverPriority: 0
        isZoneRedundant: false
      }
    ]
  }

  resource database 'sqlDatabases' = {
    name: cosmos.database
    properties: {
      resource: {
        id: cosmos.database
      }
    }

    resource content 'containers' = {
      name: cosmos.contentContainer
      properties: {
        resource: {
          id: cosmos.contentContainer
          partitionKey: {
            paths: [
              '/classKey'
            ]
            kind: 'Hash'
          }
        }
        options: {
          throughput: cosmos.contentThroughput
        }
      }
    }

    resource checks 'containers' = {
      name: cosmos.checksContainer
      properties: {
        resource: {
          id: cosmos.checksContainer
          partitionKey: {
            paths: [
              '/childId'
            ]
            kind: 'Hash'
          }
          indexingPolicy: {
            indexingMode: 'none'
            automatic: false
          }
        }
        options: {
          throughput: cosmos.checksThroughput
        }
      }
    }
  }
}

var cosmosBuiltInDataReaderRoleId = '${cosmosAccount.id}/sqlRoleDefinitions/00000000-0000-0000-0000-000000000001'
var cosmosBuiltInDataContributorRoleId = '${cosmosAccount.id}/sqlRoleDefinitions/00000000-0000-0000-0000-000000000002'

resource apiReadsContent 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-11-15' = {
  parent: cosmosAccount
  name: guid(cosmosAccount.id, identity.id, cosmosBuiltInDataReaderRoleId)
  properties: {
    roleDefinitionId: cosmosBuiltInDataReaderRoleId
    principalId: identity.properties.principalId
    scope: cosmosAccount.id
  }
}

resource appsWriteChecks 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-11-15' = {
  parent: cosmosAccount
  name: guid(cosmosAccount.id, identity.id, cosmosBuiltInDataContributorRoleId, cosmos.checksContainer)
  properties: {
    roleDefinitionId: cosmosBuiltInDataContributorRoleId
    principalId: identity.properties.principalId
    scope: '${cosmosAccount.id}/dbs/${cosmos.database}/colls/${cosmos.checksContainer}'
  }
  dependsOn: [
    cosmosAccount::database::checks
  ]
}

resource loaderWritesContent 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-11-15' = if (!empty(loaderPrincipalId)) {
  parent: cosmosAccount
  name: guid(cosmosAccount.id, loaderPrincipalId, cosmosBuiltInDataContributorRoleId)
  properties: {
    roleDefinitionId: cosmosBuiltInDataContributorRoleId
    principalId: loaderPrincipalId
    scope: cosmosAccount.id
  }
}

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: 'cae-${name}'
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

resource app 'Microsoft.App/containerApps@2025-01-01' = {
  name: 'ca-${name}'
  location: location
  dependsOn: [acsConnectionString]
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identity.id}': {}
    }
  }
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      ingress: {
        external: true
        targetPort: containerPort
      }
      secrets: [
        {
          name: 'security-key'
          keyVaultUrl: '${vault.properties.vaultUri}secrets/${keyVault.securityKeySecret}'
          identity: identity.id
        }
        amqpUrlSecret
        acsSecret
        insightsSecret
      ]
    }
    template: {
      containers: [
        {
          name: 'lantern-api'
          image: containerImage
          env: concat(sharedEnv, [
            // The user-assigned identity is ambiguous to DefaultAzureCredential without this.
            { name: 'AZURE_CLIENT_ID', value: identity.properties.clientId }
            { name: 'Firebase__ProjectId', value: firebaseProjectId }
            { name: 'Storage__BlobEndpoint', value: storage.properties.primaryEndpoints.blob }
            { name: 'Cosmos__Endpoint', value: cosmosAccount.properties.documentEndpoint }
            { name: 'Cosmos__Database', value: cosmos.database }
            { name: 'Cosmos__ContentContainer', value: cosmos.contentContainer }
            { name: 'Cosmos__ChecksContainer', value: cosmos.checksContainer }
            { name: 'Cosmos__ContentKeptMinutes', value: string(cosmos.contentKeptMinutes) }
            { name: 'Cosmos__ContentKeptEntries', value: string(cosmos.contentKeptEntries) }
            { name: 'Broker__Url', secretRef: amqpUrlSecret.name }
            { name: 'Actions__Exchange', value: actions.exchange }
            { name: 'Security__Key', secretRef: 'security-key' }
            { name: 'RateLimits__ChildrenPerMinute', value: string(childrenPerMinute) }
            { name: 'RateLimits__CodeRequestsPerMinute', value: string(codeLimits.requestsPerMinute) }
            { name: 'RateLimits__CodeRequestsPerHour', value: string(codeLimits.requestsPerHour) }
            { name: 'RateLimits__CodeChecksPerMinute', value: string(codeLimits.checksPerMinute) }
            { name: 'Email__ConnectionString', secretRef: acsSecret.name }
            { name: 'Email__Sender', value: 'DoNotReply@${emailDomain.properties.mailFromSenderDomain}' }
            { name: 'Actions__ResendAfter', value: actionResendAfter }
            { name: 'Actions__ResendConfirmedAfter', value: actionResendConfirmedAfter }
            { name: 'Actions__DoneExpiry', value: actionDoneExpiry }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: insightsSecret.name }
            { name: 'OTEL_SERVICE_NAME', value: 'lantern-api' }
          ])
          resources: {
            cpu: json(apiSize.cpu)
            memory: apiSize.memory
          }
        }
      ]
      // Zero when idle, so an unused pilot costs nothing.
      scale: {
        minReplicas: apiSize.minReplicas
        maxReplicas: apiSize.maxReplicas
      }
    }
  }
}

// Lantern.Functions: one trigger per subscriber finishes the actions the API publishes. No ingress; a message on a
// subscriber's queue wakes it, and it goes back to zero when the queues are empty.
resource functionsApp 'Microsoft.App/containerApps@2025-01-01' = {
  name: 'ca-${name}-functions'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identity.id}': {}
    }
  }
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      secrets: [amqpUrlSecret, insightsSecret]
    }
    template: {
      containers: [
        {
          name: 'lantern-functions'
          image: functionsImage
          env: concat(sharedEnv, [
            // The user-assigned identity is ambiguous to DefaultAzureCredential without this.
            { name: 'AZURE_CLIENT_ID', value: identity.properties.clientId }
            { name: 'Storage__BlobEndpoint', value: storage.properties.primaryEndpoints.blob }
            // The Functions host keeps its own state in the storage account.
            { name: 'AzureWebJobsStorage__accountName', value: storage.name }
            { name: 'AzureWebJobsStorage__credential', value: 'managedidentity' }
            { name: 'AzureWebJobsStorage__clientId', value: identity.properties.clientId }
            { name: 'Broker__Url', secretRef: amqpUrlSecret.name }
            { name: 'Actions__Exchange', value: actions.exchange }
            { name: 'Actions__RemoveWorkspaceQueue', value: actions.removeWorkspaceQueue }
            { name: 'Actions__RemoveFamilyQueue', value: actions.removeFamilyQueue }
            { name: 'Actions__ParkingQueue', value: actions.parkingQueue }
            { name: 'Actions__RetryLimit', value: string(actions.retryLimit) }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: insightsSecret.name }
            { name: 'OTEL_SERVICE_NAME', value: 'lantern-functions' }
          ])
          // The Functions host and the .NET worker are two processes.
          resources: {
            cpu: json(functionsSize.cpu)
            memory: functionsSize.memory
          }
        }
      ]
      scale: {
        minReplicas: functionsSize.minReplicas
        maxReplicas: functionsSize.maxReplicas
        rules: [for queue in [actions.removeWorkspaceQueue, actions.removeFamilyQueue]: {
          name: queue
          custom: {
            type: 'rabbitmq'
            metadata: {
              protocol: 'amqp'
              queueName: queue
              mode: 'QueueLength'
              value: '1'
            }
            auth: [
              {
                secretRef: amqpUrlSecret.name
                triggerParameter: 'host'
              }
            ]
          }
        }]
      }
    }
  }
}

output url string = 'https://${app.properties.configuration.ingress.fqdn}'
output sqlServerName string = sqlServer.name
output sqlServerHost string = sqlServer.properties.fullyQualifiedDomainName
