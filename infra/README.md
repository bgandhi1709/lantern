# Lantern infrastructure

Base infrastructure for Lantern, environment `uat`, deployed into the existing `rg-lantern-dev`
(Central India). One file, `main.bicep`; the environment is in `params/lantern.uat.bicepparam`.
It creates the Container App fully wired (Firebase project id, the SQL connection string, the
`security-key` secret from Key Vault) but on a
placeholder image; the API release sets the real image and port (`.github/workflows/api.yml`),
nothing else.

## 1. Bootstrap, once

```bash
infra/bootstrap.sh rg-lantern-dev uat
```

Needs Owner or User Access Administrator on the resource group. Safe to run again. It creates the
identity `id-lantern-uat`, the Key Vault `kv-lantern-uat`, the roles the identity needs (Storage Blob Data Contributor, Storage Blob Data Owner (the Functions host's own state) and Monitoring Metrics Publisher (telemetry export) on the resource group, Key Vault Secrets User on the vault),
a Storage Blob Data Contributor role on the resource group for whoever uploads the Board content, with a third argument (the deploy app's client id, the GitHub variable `AZURE_CLIENT_ID`) Key Vault Secrets User on the `amqp-url` secret alone for the deploy identity, the secret `security-key`, only if missing, and the secret `amqp-url` as a placeholder, only if missing.

**`security-key` derives the uid hash key. Rotating it makes every registration unreadable.**
Save a copy (the script prints the command). Lantern holds no Family key: each Family's personal fields are
locked on the phone with a key only the Parent can open (D66, [ADR-0010](../docs/adr/0010-family-key-held-by-the-parent.md)).
The old `family-field-key` in the vault is no longer used; it can be deleted once no Family on the old scheme remains.

### The broker URL (`amqp-url`)

Actions go through a CloudAMQP LavinMQ instance (RabbitMQ-compatible) on the free plan ([D119](../docs/ideation/decision-log.md), issue #173). Its AMQPS URL holds the broker password and is the one connection string in Azure, held as the Key Vault secret `amqp-url` (the name is `keyVault.amqpUrlSecret` in the bicepparam). Only CloudAMQP can issue it, so `bootstrap.sh` creates a placeholder (value and content type `placeholder`) and you replace it. Create a LavinMQ instance on the CloudAMQP free plan, copy its AMQPS URL, then paste it once at the hidden prompt (the URL goes to no file, no shell history and no GitHub secret):

```bash
read -rsp 'AMQPS URL: ' URL; echo
az keyvault secret set --vault-name kv-lantern-uat -n amqp-url --file <(printf '%s' "$URL"); unset URL
```

Setting it with no `--content-type` clears the placeholder flag. The release preflight reads the secret's content type through Azure Resource Manager, because the deploy identity has Contributor only and must not read secret values, and fails while the secret is missing or still the placeholder. It cannot see a wrong value, so paste the URL once and check it is one `amqps://user:password@host/vhost`.

**Rotate:** change the password or URL in CloudAMQP, run the same two commands, then restart both apps (`az containerapp revision restart` on `ca-lantern-uat` and `ca-lantern-uat-functions`). They read the secret when a revision starts.

## 2. Deploy

```bash
az deployment group what-if -g rg-lantern-dev -f infra/main.bicep -p infra/params/lantern.uat.bicepparam
az deployment group create  -g rg-lantern-dev -f infra/main.bicep -p infra/params/lantern.uat.bicepparam
```

Re-run `bootstrap.sh` with the deploy client id before the first release that applies the broker topology (`infra/bootstrap.sh rg-lantern-dev uat <AZURE_CLIENT_ID>`), once the real `amqp-url` is set. The release preflight fails with the fix if a role is missing.

The deploying account needs Contributor only. It creates the Azure SQL server `sql-lantern-uat` with the database `lantern` on the free offer (paused, not billed, when the month's free limit runs out; Entra sign-in only, the deploy identity as admin; [ADR-0021](../docs/adr/0021-family-data-in-azure-sql.md)), the storage account `lanternuat` with the private `family` blob container (every Child's Workspace, a folder per Class; blob soft delete and versioning are off, so a deleted Child's files really go), the private `ncert` and `ssc` blob containers (each Board's Books, ready to read; layout in
[`docs/architecture/contracts`](../docs/architecture/contracts/README.md)), a Log Analytics workspace with a retention and a daily ingestion cap from the bicepparam, a workspace-based Application Insights `appi-lantern-uat` (no ingestion key: both apps sign in with the identity; its connection string reaches them as the secret ref `appinsights-connection-string`), and the Container
Apps environment with two apps (each 0 to 1 replica, the identity attached): the API `ca-lantern-uat`, and `ca-lantern-uat-functions`, which runs `Lantern.Functions` with no ingress and is woken by one KEDA `rabbitmq` rule per subscriber queue when a message arrives ([ADR-0018](../docs/adr/0018-actions-are-published-and-subscribed-on-cloudamqp.md)). All names come from
`environmentName`. The template reads the identity and the Key Vault by name and wires the app's
settings: `Firebase__ProjectId` (a param, not a secret), `Sql__ConnectionString` (the server, with the identity as user), `Storage__BlobEndpoint` (read from the
storage account), `Broker__Url` (the `amqp-url` Key Vault secret ref), `Actions__Exchange` (read by both apps) and `Actions__RemoveWorkspaceQueue` and `Actions__RemoveFamilyQueue` (the Functions app's triggers), `Security__Key` (a Key Vault secret reference), and `AZURE_CLIENT_ID` (the identity's client id, needed since
`DefaultAzureCredential` can't otherwise tell which user-assigned identity to use). Every name and tuning value (the SQL database, the Workspace container, the Key Vault secret name, the exchange and queue names, each app's size and scale, the children rate limit, the action resend delays and the expiry of finished actions) is written once in `params/lantern.<env>.bicepparam`; the template passes each to the apps as an env var and `bootstrap.sh` reads the Key Vault secret name from the same file, so nothing environment-specific is hard-coded in the apps (D36).

The release migrates the database with `infra/migrate-sql.sh` before the template puts the new images live, so new code never meets an old schema, and once more after it (on the first release the server only exists then; later it changes nothing). The script lets the runner's address through the SQL firewall, runs `Lantern.Migrator` as the deploy identity (the numbered scripts in `Lantern.Migrator/Scripts`, then read and write for `id-lantern-uat`), prints how long the first connection took (the wake from pause) and removes the rule. The GitHub variable `AZURE_CLIENT_ID` is also the SQL admin (`SQL_ADMIN_CLIENT_ID` in the workflow). Only one free database is allowed per subscription.

The release sets the real images and the API's port by deploying this template with them (`CONTAINER_IMAGE` for the API,
`FUNCTIONS_IMAGE` for the Functions app). Until then the params file uses a placeholder image on port 80 for both. A release passes the new
images and port itself; `infra-check` reads the running ones (`keep-running-image.sh`) so its what-if never shows the
placeholder coming back.

### Cosmos DB for Board content

`main.bicep` creates the Cosmos DB account `cosmos-lantern-uat` ([ADR-0020](../docs/adr/0020-three-layers-of-storage.md), spec #204), the database `lantern`, the container `content`, partitioned on `/classKey` with 600 RU/s, and the container `checks`, partitioned on `/childId` with 400 RU/s (the `cosmos` param in the bicepparam; D156). The API and Functions identity reads the account and writes `checks` only. The names are written once there and the app never creates any of them. The account is on the free tier (the first 1,000 RU/s and 25 GB), and a subscription has one free-tier account, chosen when the account is created: if another account in the subscription already holds it, the deployment fails and the template is changed here. Key sign-in is off (`disableLocalAuth`), so every caller signs in with Entra ID and a Cosmos DB data role.

- The managed identity the API and Functions share gets the built-in Data Reader role on the account and the Data Contributor role on the `checks` container only (D156), so `content` stays read-only to the apps. `checks` indexes nothing, because a Check is only read by id.
- Whoever loads the content needs the built-in Data Contributor role. The release passes no `LOADER_PRINCIPAL_ID`, so grant it once by hand, or set `LOADER_PRINCIPAL_ID` to an object id for a manual deployment:
  `az cosmosdb sql role assignment create -g rg-lantern-dev -a cosmos-lantern-uat --role-definition-id 00000000-0000-0000-0000-000000000002 --scope / --principal-id $(az ad signed-in-user show --query id -o tsv)`
- The subscription must have the `Microsoft.DocumentDB` provider registered: `infra/bootstrap.sh` registers it with the others, and the release preflight fails with that fix while it is not. The deploying identity cannot register a provider.
- The one-off migration loaded the `ncert` and `ssc` Boards into the container (D136). The API reads Subjects, Chapters and Plans from it, with the endpoint, database and container names passed as `Cosmos__*` settings; `Lantern.Functions` is given none of them.
- The local stack runs the Linux emulator (`cosmos` in `deploy/local/docker-compose.yml`, host port 8091, because Metro holds 8081).

### The One-time code email (`acs-connection-string`)

The One-time code ([ADR-0019](../docs/adr/0019-one-time-code-emailed-through-azure.md), D125) is emailed through Azure Communication Services. `main.bicep` creates the Email Communication Service `email-lantern-uat`, Azure's managed domain on it, and the Communication Service `acs-lantern-uat` linked to that domain. It also writes the service's connection string to the Key Vault secret `acs-connection-string` (the name is `keyVault.acsConnectionStringSecret`), so nothing is pasted by hand. The API reads it as `Email__ConnectionString` and sends from `DoNotReply@<managed domain>` (`Email__Sender`). The data location is `emailDataLocation` in the bicepparam (`India`); if Azure refuses it for email, change that one value.

Azure has no built-in role that lets an identity send email with Entra sign-in short of Contributor, so the API signs in with the connection string. The managed domain is for testing: it is rate limited and its mail may land in spam. Before real Families add a custom domain to the same Email Communication Service (SPF and DKIM records) and change `Email__Sender`; no code changes. Re-run `infra/bootstrap.sh` once so the `Microsoft.Communication` provider is registered; the preflight fails with that fix if it is not.

### Watching and inspecting UAT

`scripts/watch-uat.sh queues|api|functions` follows the CloudAMQP queues (read with the `amqp-url` secret, never printed) and the two apps' console logs, and reconnects when the app redeploys or scales to zero. `scripts/uat-family.sh show` lists the rows and Workspace blobs UAT stores. `scripts/uat-family.sh delete <familyId>` is a dry run until `UAT_CONFIRM=<familyId>` is set, and it never touches the Board content in `ncert` and `ssc`. Both need `az login`.

## 3. GitHub Actions

There is one workflow, `.github/workflows/api.yml`, and it runs when `apps/lantern-api/**` or `infra/**` changes.
The `infra-check` job lints the Bicep, runs `infra/preflight.sh` (providers registered, identity roles present) and
`what-if`, all read-only, on every PR. The `deploy` job waits for the reviewer on the `uat` environment, then applies
`infra/main.bicep` with the new API and Functions images and the API's port in one deployment, so an infra change and
an API release go out together and never collide. A release runs only from `main`: a merge or a manual run there
(D152); a PR never deploys, and nothing is deployed until you approve. UAT is one
environment, so the last approved release wins. A manual run on any other branch cannot sign in to Azure: the app
registration trusts only the `pull_request`, `main` and `environment:uat` subjects (`github-setup.sh`, in `lantern-utilities`).

```bash
infra/github-setup.sh rg-lantern-dev uat   # once, from the lantern-utilities repository: Entra app with OIDC, Contributor on the group, variables
```

No secret is stored for Azure. The variables are `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` and
`AZURE_SUBSCRIPTION_ID`.

## 4. Checks around the API release

The end-to-end tests run in Docker, not against UAT: the `e2e-docker` job in `.github/workflows/api.yml` brings up
`deploy/local` and runs them on every PR and push, and the release waits for it (decision D28). The gated `deploy`
job adds two cheap checks of its own. Before it deploys, a read-only preflight confirms `id-lantern-uat` still
has the Storage data roles from `bootstrap.sh`, and fails with the fix if not. After the deploy, a smoke
check confirms `/health/live` answers 200 and `/v1/me` without a token answers 401.

If you set up the earlier cloud E2E, these are no longer used and can be deleted by hand: the `uat-e2e` GitHub
environment, the `env-uat-e2e` federated credential on the Entra app, its `Storage Table Data Contributor` role on
`lanternuat`, the Firebase `github-actions` OpenID Connect provider, the `FIREBASE_WEB_API_KEY` secret and the
`github-e2e-tests-lantern-ai-bg` service account.

## The broker topology

`infra/topology.json` is the exchange, the queues and the bindings (ADR-0018). The `deploy` job runs `infra/apply-topology.sh` before the Bicep deployment, reading `amqp-url` with the deploy identity's one-secret role. It declares each entity through the broker's management API and is safe to repeat. A queue whose arguments differ from the file is deleted and declared again, but only while it is empty: if it holds messages the script stops and names the queue, so drain it (or wait for the Functions app to) and release again. It reads `RETRY_DELAY_SECONDS` (the release takes it from `actions.retryDelaySeconds` in the bicepparam; the local stack sets 2). To run it by hand: `read -rsp 'AMQPS URL: ' AMQP_URL; echo; export AMQP_URL; RETRY_DELAY_SECONDS=300 infra/apply-topology.sh`. It also takes the URL as its first argument and another topology file as its second.

### Retry, the parking queue and its alarm (#178, D135)

A failed action is retried by the Functions extension five times at once, then rejected to `lantern.retry`, which routes it to the subscriber's own `{queue}-delay` queue. The message waits `retryDelaySeconds` there (300 in UAT), then returns to the work queue. Each return counts one cycle in the message's `x-death` header. After `retryLimit` retries (143 in UAT, so the 144th delivery, at about 12 hours) the Function publishes the message to `parking` and acknowledges it. `retryDelaySeconds` times `retryLimit` must stay under `actionDoneExpiry` (12 hours), or a late retry finds its ledger row expired and does nothing; a test fails if it does not. A parked action keeps its ledger row, so the API's hourly resend of an unfinished action (D133) tries it again.

A message reaches `parking` in two ways: the Function parks it after the limit, or its key has no binding (the alternate exchange). Each cycle of a permanently failing message counts about ten messages against CloudAMQP's 2 million a month (the five attempts, the republishes and the delay queue), so one costs about 1,400 over its life.

**The parking alarm** is a CloudAMQP queue alarm, not Azure Monitor, which cannot read a CloudAMQP queue depth. Create it once in the CloudAMQP console: Alarms, new alarm, type Queue, queue regex `^parking$`, message type Ready, value threshold 0 (greater than), time threshold 30 seconds, and the founder's email as recipient. It sees both ways into `parking`. Check it by publishing any message to the `lantern.parking` exchange from the management API and waiting for the email. UAT's `parking` already holds the messages parked by the `ssc1-english` defect (D134): purge it first (management API `DELETE /api/queues/%2F/parking/contents`, after reading what is in it), or the alarm fires the moment it is created. A script is not written because the Console API's alarm endpoints are unverified (D135).

**After the first release with this change,** publish one body no Function can decode to `lantern.actions` with the key `remove-family` and watch `scripts/watch-uat.sh queues`: `remove-family-delay` should fill and empty every 5 minutes with `x-death` counting up, and for a short test, lower `retryLimit` for the run. The Docker E2E proves the counting on LavinMQ, the engine UAT runs on; this checks the same on CloudAMQP once.

A new subscriber adds its queue, its `-delay` queue and their bindings to the file and its name to `actions` in the bicepparam (`new event` in `docs/architecture/recipes.md`).

## Removing the Service Bus namespace

ARM incremental deployments do not delete a resource the template dropped, so after the first release on CloudAMQP is verified (the smoke check passes, and a Child delete through UAT finishes with the Functions app waking from zero), delete the namespace by hand, then remove the `Microsoft.ServiceBus` provider registration only if nothing else in the subscription uses it:

```bash
az servicebus namespace delete -g rg-lantern-dev -n sb-lantern-uat
```

The `Azure Service Bus Data Owner` role of `id-lantern-uat` on the resource group is no longer used; remove it with `az role assignment delete --assignee <identity principal id> --role "Azure Service Bus Data Owner" --scope <resource group id>`.

## Board containers

`ncert` and `ssc` hold each Board's built content and media. The API streams each Concept's video and poster from them (D141), and reads all other content from the shared documents in Cosmos DB (ADR-0020). The per-Child copy that `Lantern.Functions` once made from them is gone (D139).

**Once, after the release of #209:** delete the `create-workspace` and `create-workspace-delay` queues from CloudAMQP (`apply-topology.sh` only adds, so it never removes them), and empty the `family` container of what the copy left (D137: no pilot Family exists).

## Not here yet

A paid CloudAMQP plan, Foundry, a prod environment.

## Tracing one request

[ADR-0006](../docs/adr/0006-one-trace-in-application-insights.md): the API and the Function run share one `operation_Id` once #179 carries the trace through the broker; until then the trace stops at the publish. In Application Insights, Logs, take the id from Transaction search (or a request's `operation_Id`) and run:

```kusto
union requests, dependencies, traces, exceptions
| where operation_Id == "<operation id>"
| project timestamp, itemType, cloud_RoleName, name, target, resultCode, message, severityLevel
| order by timestamp asc
```

A resend after an API start has its own `operation_Id`; its `ResendAction` dependency carries the original request's trace in `customDimensions` (span links). Telemetry is off when `APPLICATIONINSIGHTS_CONNECTION_STRING` is unset, as in `deploy/local`.
