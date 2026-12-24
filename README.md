# Lantern

*Light the way, one lesson at a time.*

Lantern is a non-profit app that helps parents with limited schooling teach their children at home.
It is funded by helper groups and the project's own founder, and it shows what AI can do for
ordinary families.

## The problem

A mother, 35, studied in Gujarati medium and reads a little English. Her son, 6, is in Class 1 at a
CBSE school that teaches English, Hindi and French. Every evening she struggles to get him to focus,
explain his lessons, finish homework and answer his questions. Searching gives generic answers and
tuition is not affordable.

## What Lantern does

Lantern is built for the parent, not as a tutor that replaces her. She sets up her child once, picks
a subject and a chapter, and gets a plain explanation in her own language, a way to explain it to a
6-year-old, and a short activity to do together. Every answer is **grounded in the child's actual
books**, so the AI does not make things up for a child.

## How it is built

The diagram is [`docs/architecture/lantern-architecture.html`](docs/architecture/lantern-architecture.html)
(open it in a browser). Two halves meet only in private Blob containers:

- **Content**, made outside this repo: the private `ncert` and `ssc` Blob containers hold each Board's
  Books ready to read ([`docs/architecture/contracts`](docs/architecture/contracts/README.md)). Extracting the
  syllabus is part of a separate repository, `lantern-utilities` (ADR-0017).
- **Runtime**, on Azure: the Parent app talks to an ASP.NET API, and queued work runs in
  `Lantern.Functions` through a CloudAMQP broker that delivers each action to every subscriber (ADR-0018).
- **Privacy.** The phone locks personal details with a Family key only the Parent can open, through
  the emailed Recovery code (ADR-0010, ADR-0015), so Lantern stores them but cannot read them.
  Terms are in [`GLOSSARY.md`](GLOSSARY.md).

| Area | Choice |
| --- | --- |
| Parent app | Expo (React Native, TypeScript), Android first ([ADR-0007](docs/adr/0007-parent-app-in-expo.md)) |
| Sign-in | Firebase Authentication (Google) |
| Backend | ASP.NET on .NET 10 in Azure Container Apps, plus Azure Functions for queued actions |
| Storage | Azure SQL (Family data), Cosmos DB (content), Blob (files), CloudAMQP (LavinMQ) for actions |
| AI | Claude through the Anthropic API, in a Node.js agent service (ADR-0008) |
| Infrastructure | Bicep, deployed by GitHub Actions |

## Status

- **Content.** The NCERT and SSC Books are in their containers; extracting them is a separate repository. Cosmos DB holds them as documents, loaded once by a one-off migration (ADR-0020, #205); every Child reads the shared copy, so a new Child has Subjects at once (#209).
- **Family data.** Family, Parent, Child, Plan progress and the action ledger are in Azure SQL on the free offer, through EF Core and a Family filter; the release applies the schema with `Lantern.Migrator` (ADR-0021, #210 to #217, #229).
- **Infrastructure.** UAT is deployed from Bicep by `api.yml` ([`infra/README.md`](infra/README.md)). Actions are published and subscribed on a CloudAMQP LavinMQ broker (ADR-0018, #176), each subscriber with its own done marker (#177); a failed action waits in a delay queue, is parked after 143 retries and raises a CloudAMQP alarm (#178); one trace through the broker follows (#179).
- **API.** Register, `me`, Family and Child management (a Child is deleted behind an emailed Delete code, ADR-0019), Workspaces, Subjects, Chapters, a Chapter's Attempts and Checks, and a Chapter's whole Plan with each Concept's video and poster, Start, and each Concept opened are built (content from Cosmos DB, #206, #225, #230, #231), and the
  end-to-end tests gate each release. Run it locally with [`deploy/local/README.md`](deploy/local/README.md).
- **Parent app.** Sign-in, registration, Home, Add a child, Chapters (Concepts checked, search, history), the Plan with Start and each Concept's stage (#225, #230, #231), Unlock, Settings and anonymous usage
  numbers after Consent are built ([`client/lantern-android/README.md`](client/lantern-android/README.md)).
- **Next.** Finish Plan mode (milestone "Pilot - Plan mode"), then Ask and Check.

How we work (cycle, skills, standards) is in [`docs/agents/workflow.md`](docs/agents/workflow.md) and
[`CODING_STANDARDS.md`](CODING_STANDARDS.md). Decisions are in
[`docs/ideation/decision-log.md`](docs/ideation/decision-log.md) and [`docs/adr`](docs/adr); work is
tracked in [Issues](../../issues).

## Git hooks

Run `npm install` once at the repo root to install Husky. `scripts/pre-commit.sh` then builds .NET
changes with no warnings, checks `dotnet format` and runs the unit tests (they need `azurite` on the
PATH), and checks app changes with typecheck, lint, format and Jest.

## License

Source-available under the [PolyForm Noncommercial License 1.0.0](LICENSE): free for families,
schools, charities and other non-profits. Commercial use needs written permission: open an issue.
The agent skills in `.claude/skills` keep their own licenses.
