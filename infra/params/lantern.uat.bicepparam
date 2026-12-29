using '../main.bicep'

param environmentName = 'uat'

param sql = {
  database: 'lantern'
  autoPauseDelayMinutes: 60
}

param sqlAdminClientId = readEnvironmentVariable('SQL_ADMIN_CLIENT_ID')

// The Workspace container keeps its first name: renaming it would leave every existing Workspace behind.
param containers = {
  workspaces: 'family'
  ncert: 'ncert'
  ssc: 'ssc'
}

param cosmos = {
  database: 'lantern'
  contentContainer: 'content'
  contentThroughput: 600
  checksContainer: 'checks'
  checksThroughput: 400
  contentKeptMinutes: 30
  contentKeptEntries: 2000
}

param loaderPrincipalId = readEnvironmentVariable('LOADER_PRINCIPAL_ID', '')

param keyVault = {
  securityKeySecret: 'security-key'
  amqpUrlSecret: 'amqp-url'
  acsConnectionStringSecret: 'acs-connection-string'
}

param actions = {
  exchange: 'lantern.actions'
  removeWorkspaceQueue: 'remove-workspace'
  removeFamilyQueue: 'remove-family'
  parkingQueue: 'parking'
  retryDelaySeconds: 300
  retryLimit: 143
}

param apiSize = {
  cpu: '0.25'
  memory: '0.5Gi'
  minReplicas: 0
  maxReplicas: 1
}

param functionsSize = {
  cpu: '0.5'
  memory: '1Gi'
  minReplicas: 0
  maxReplicas: 1
}

// 30 days kept; 1 GB a day is far above pilot traffic and stops a runaway from costing more than a few rupees a day.
param telemetry = {
  retentionDays: 30
  dailyCapGb: 1
}

param childrenPerMinute = 30

param codeLimits = {
  requestsPerMinute: 1
  requestsPerHour: 5
  checksPerMinute: 5
}

param emailDataLocation = 'India'
param actionResendAfter = '00:05:00'
param actionResendConfirmedAfter = '01:00:00'
param actionDoneExpiry = '12:00:00'

// Empty placeholder apps. The API release sets the real images and the API's port.
param containerImage = readEnvironmentVariable('CONTAINER_IMAGE', 'mcr.microsoft.com/k8se/quickstart:latest')
param functionsImage = readEnvironmentVariable('FUNCTIONS_IMAGE', 'mcr.microsoft.com/k8se/quickstart:latest')
param containerPort = int(readEnvironmentVariable('CONTAINER_PORT', '80'))

// Not a secret; see main.bicep. The only Firebase project so far, used for uat and local dev too.
param firebaseProjectId = 'lantern-ai-bg1709'
