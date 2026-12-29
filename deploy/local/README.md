# Run the API locally over HTTPS

Serves the API at `https://local.lantern.api` in Docker, with stand-ins beside it for everything that is not local: an Azurite blob emulator, SQL Server 2022 (`sql`, on `127.0.0.1:14330`, user `sa`), the Cosmos DB Linux emulator (`cosmos`), the Firebase
Auth Emulator, and LavinMQ (the engine CloudAMQP hosts) with the real `Lantern.Functions` image beside the API.
Works from WSL and from Windows.

## Setup (once)

Docker is required. Everything else is done by the script.

| Where you work | Run |
| --- | --- |
| WSL / Linux | `deploy/local/setup.sh` |
| Windows | `deploy/local/setup.ps1` from any PowerShell (it asks for elevation itself) |

On WSL, `setup.sh` also runs `setup.ps1`, so the Windows browser and tools work too. Pass
`--no-windows` to skip that. `--dry-run` (bash) and `-WhatIf` (PowerShell) print the changes and
make none. `--remove` / `-Remove` undoes everything.

The script:

1. generates a certificate for `local.lantern.api` in `deploy/local/certs/` (git-ignored), using an
   `alpine` container so the result is identical on every platform;
2. maps `local.lantern.api` to `127.0.0.1` in the hosts file;
3. trusts the local CA (Windows: Local Machine root store; Linux: `update-ca-certificates`).

The CA can only sign for `local.lantern.api` and `10.0.2.2` (the Android emulator's name for this computer, used by [`client/lantern-android`](../../client/lantern-android/README.md#debug-against-local-docker)), and its private key is discarded after the
certificate is issued, so trusting it does not weaken TLS for any other site. Certificates made before `10.0.2.2` was added need `--force` once. The certificate lasts
365 days; run the script with `--force` / `-Force` to renew it.

## Run

```sh
docker compose -f deploy/local/docker-compose.yml up --build
```

Then open <https://local.lantern.api/health/live>. Without a token, `https://local.lantern.api/v1/me`
returns 401, which is correct. The Development settings apply (`Firebase:ProjectId` and a throwaway
`Security:Key`). Set `LANTERN_HTTPS_PORT` if port 443 is taken; the URL then needs that port.

## Sign in and test end to end

The Firebase Auth Emulator replaces Google sign-in. On start the API also writes a dev Family: two Parents (`dev-parent-1`,
`dev-parent-2`) and ten Children, one in each Class from 1 to 10, each with a Workspace.

This lives in `tests/lantern-api/Lantern.Api.Test.Integration.Host`, not in the API. `deploy/local/api.Dockerfile` runs the
API through that host (a `WebApplicationFactory` on Kestrel, so the stand-ins replace the API's own registrations); the
production `Dockerfile` never contains it. The E2E tests are in `tests/lantern-api/Lantern.Api.Test.Integration`.

```sh
deploy/local/token.sh dev-parent-1                          # an ID token; any uid works, new ones are created
curl --cacert deploy/local/certs/ca.crt --resolve local.lantern.api:443:127.0.0.1 \
  -H "Authorization: Bearer $(deploy/local/token.sh dev-parent-1)" https://local.lantern.api/v1/me

# The whole flow as tests: seeded Family, register, 409, isolation, tokens that must be refused
E2E_BASE_URL=https://local.lantern.api E2E_AUTH_EMULATOR=http://127.0.0.1:9099 \
  dotnet test --project tests/lantern-api/Lantern.Api.Test.Integration --filter-trait "Category=E2E"
```

`GET https://local.lantern.api/dev/outbox?to=<email>` (this Docker host only) lists the emails the API would have sent, in place of Azure Communication Services; a One-time code is the 6 digits in the text. The E2E tests read it. `POST https://local.lantern.api/dev/seed-progress` (this Docker host only, never the real API) gives every Child that has none a sample history in SQL: one Chapter checked and then started again, one Checked and two Planned. Add `?childId=` for one Child. The E2E tests call it for their own Child, and it is how to see the Chapter history on the emulator for a Child registered through the app.

On every start the API container also turns each Class manifest it finds in the `ncert` and `ssc` containers into the class document of the local Cosmos DB emulator (database `lantern`, container `content`), standing in for the one-off migration (D136, D138): the API reads Subjects, Chapters and a Chapter's place from there, so a new Child has Subjects at once. It creates the database and its containers itself (`content`, and `checks`, partitioned on `/childId`, where a Check's document lives), because the emulator has no Bicep. The emulator runs over http (`http://127.0.0.1:8091` on the host, the public emulator key; not 8081, which Metro needs), so no code skips a certificate check. After `load-uat-masters.sh` the class documents hold UAT's real content.

The API container seeds synthetic `ncert` and `ssc` containers into Azurite on start (NCERT Classes 1 to 10, SSC Classes 1 to 5; never publisher text), each with its Class manifests (`manifest/class-N.json`) and refined Chapters; the class documents above are made from them, and `dev/seed-progress` takes its sample Concepts from the Plan documents. Registering or adding a Child starts no background work. Deleting a Child goes through LavinMQ to the `functions` container, so those E2E tests poll for up to a minute. `broker-topology` runs `infra/apply-topology.sh` (the script the release runs on UAT, with a 2-second retry delay) against LavinMQ and holds the API and the Functions app back until the exchange and queues exist, because an action published before then is parked. The broker's management API is at <http://127.0.0.1:15672> (guest, guest), where `BrokerE2ETests` publishes an unroutable key, publishes a body no Function can decode (retried through the delay queue twice, then parked, because the Functions container sets `Actions__RetryLimit` to 2) and binds a second queue to one.

CI runs the same tests in its `e2e-docker` job on every PR and push, and the release waits for it, so what passes here
is what gates the release. They do not run against real UAT.

**The real masters.** The seeded `ncert` and `ssc` containers are synthetic so CI needs no Azure access. To run on the data UAT runs on,
`deploy/local/load-uat-masters.sh` (after `az login`) empties the local Azurite and copies both containers whole from the UAT storage account
(about 2 GB, mostly pictures; kept outside the repo in `LANTERN_MASTERS_DIR`, default `~/Work/lantern-data/uat-masters`), and the stack is then
started with `LANTERN_SEED_BOARD_MASTERS=false` so the synthetic seeder leaves them alone. `scripts/verify-env.sh up` does both. `--force`
loads again.

None of this can reach another environment: the stand-ins are not in the API or its production image. The emulator's
tokens are unsigned, so the local host relaxes signature checking; issuer, audience and expiry are still checked (the
tests prove a wrong one gets 401).

Blob data is kept in the `lantern-local_azurite-data` volume; the API applies the SQL schema on start, and SQL data lives in the container. Reset both with
`docker compose -f deploy/local/docker-compose.yml down -v`.

## Notes

- **WSL rewrites `/etc/hosts` on restart.** Add `[network]` and `generateHosts=false` to
  `/etc/wsl.conf` to keep the entry. The Windows hosts file is not affected.
- **Firefox** uses its own certificate store. Set `security.enterprise_roots.enabled` to `true` in
  `about:config` to make it use the Windows one.
- **Android emulator:** the emulator does not read the PC's hosts file, so `local.lantern.api` will
  not resolve inside it. This needs its own solution when the app work starts.
- The Azurite account key in `docker-compose.yml` is Azurite's published development key, not a
  secret.
