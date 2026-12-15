# Working cycle

One issue, one pass through these steps. Work inline: no subagents unless the user asks for one by name. `/code-review` (step 6b) is the one skill that runs subagents, by design; `/security-review` runs inline.

Work under `client/` (the Expo app) follows `docs/agents/app-workflow.md` instead.

| # | Step | How | Output |
|---|---|---|---|
| 0 | Ticket | Pick the issue first. A new idea goes through `/ideate` (grill, milestone, diagram, spec, stories) before it reaches here. Small scope. | Issue with label |
| 1 | Grill | `/grill-with-docs`, at most 15 questions. Stop early once decisions settle. Terms go to `GLOSSARY.md`, hard-to-reverse calls to an ADR. | Decisions |
| 2 | Tech pass | Agent lists the areas the issue touches and loads only the matching skills from the routing table. | Skills loaded |
| 3 | Plan | Before planning any change to code under `apps/` or `libs/`, read `docs/architecture/recipes.md` and `docs/architecture/code-glossary.md` (the `backend-architecture` skill). Plan in chat: the recipe(s) the change follows, each new class with its glossary suffix, layer and reference class, behaviours to test, files touched, risks. A class with no glossary suffix, or a step against a recipe, is a divergence: ask first. User approves in one word. | Approved plan naming recipes and suffixes |
| 4 | Implement | Re-read the recipe being followed before its first edit, and follow its steps in order. `/implement`, driving `/tdd` one red-green slice at a time. Build and run single tests as you go, the full suite once at the end. No commit or push until the founder asks: every push runs the workflows and redeploys UAT (D152). | Changes in the working tree |
| 5 | Verify | By default on the founder's phone against UAT (debug build through local Metro, D152), after the full local test suites; never run a flow on the phone that clears app state, signs out, registers, or adds or deletes a Child or Family. Only when the founder asks: start from a clean slate (see below) and `/verify` against local Docker, in the real working tree: a scratch copy proves nothing about what the user builds. Old files a restructure leaves behind move to `~/lantern-stale/` before the build. The full suite includes the architecture tests (`Lantern.Api.Tests/Architecture`). Write down every test scenario. | Scenario list |
| 6 | Security | `/security-review` on the branch diff, before the PR. Fix findings in the same branch. Check the security rules in `CODING_STANDARDS.md`, including its abuse cases: for anything touching sign-in, keys or a Family's data, write who holds what and what each may get, and give each row a test or a recorded accepted cost. | Findings fixed or recorded |
| 6b | Code review | `/code-review origin/main` on the whole branch: Standards, Spec and Performance reviewers in parallel (`CODING_STANDARDS.md` section 11 is strict). Fix every hard violation and every unrecorded spec deviation in the same branch; a rule the code has outgrown is amended with a decision-log entry, never worked around. List the judgement calls you left, and why, in the PR. | Reviewers' findings fixed or recorded |
| 7 | PR | When the founder says to release: one commit, one push (one CI run, one UAT deploy). `/pr` with the scenarios and acceptance criteria. Edit a PR description only after the commit it describes is pushed. | PR |
| 8 | Doc sync | Root `README.md` (Status: one line per area, the whole file under 5,000 characters; detail goes in the ADRs, the decision log and the area READMEs), `docs/ideation/decision-log.md`, ADRs, any README or skill the change touches. | Docs match the code |
| 9 | Review | User reviews on GitHub. Fix, reply as Claude, resolve the threads. | Resolved threads |
| 10 | Retro | Ask the user to run `/retro` in the same session, before `/clear`; only the user can start it. Mechanical misses become checks, judgement calls go to `CODING_STANDARDS.md`. | Environment fixes |
| 11 | Clean up | Once the PR exists, leave the machine as you found it (see below). After the retro, `scripts/clean-branch-actions.sh` deletes the branch's finished workflow runs and its deployment records, keeping the latest commit's checks for the merge; after the merge, run it again with the branch name to take those too. | Nothing running, disk freed, Actions shows the branch's latest checks only |

Skip `/to-spec` and `/to-tickets` at this scope. Use them only when the work spans several sessions.

## Clean slate

A stale emulator, Metro cache, installed app or Docker image shows old code, and each restart costs a verify. So a verify begins with nothing running and ends with nothing running.

- **Start:** for app work run `scripts/verify-env.sh up`. It tears everything down first, then starts the Docker stack, one emulator, one Metro with `--clear` and a fresh install of the app. For API-only work, `docker compose -f deploy/local/docker-compose.yml down` before `/verify` does the same.
- **Change code mid-verify:** for a JS-only change run `scripts/verify-env.sh metro` (Metro restarts with `--clear` and the app reopens). For anything native, or an API change, run `up` again. A phone showing the old screen means Metro served a cached bundle: run `metro`. If it keeps happening, run `sudo scripts/raise-inotify-limit.sh` once.
- **Local stack only:** `up` and `metro` export the local API and Auth emulator addresses themselves, so `client/lantern-android/.env` (which may name UAT) does not decide where a local verify points.
- **Watching UAT:** `scripts/watch-uat.sh queues|api|functions` follows CloudAMQP and the two apps' logs. `scripts/uat-family.sh show` lists what UAT stores; its `delete` is a dry run until `UAT_CONFIRM=<familyId>` is set.
- **Clean up:** after the PR is created run `scripts/verify-env.sh down --deep`. It stops Metro and the emulator, uninstalls the app, takes the Docker stack down, removes this stack's own images and the whole build cache (other projects' images stay), deletes Metro's cache and prints the disk left. The next `up` pulls the base images again (about 2.5 GB); plain `down` keeps them.
- Start every long-lived process you launch (emulator, Metro) with `setsid nohup`, and stop one by PID: `kill $(pgrep -f '[n]ame')`, where the brackets keep the pattern out of your own command line. A hook rejects `pkill -f` and `killall`.
- Maestro owns the emulator's accessibility service, so run no `adb uiautomator` while it works, and filter a log monitor to one tag.

## Divergence guard

The established path is whatever is recorded in `GLOSSARY.md`, `docs/adr/`, `docs/ideation/decision-log.md`, the approved plan, `CODING_STANDARDS.md`, or `docs/architecture/` (the code glossary and recipes).

When an idea, request or edit would depart from it, in ideation or in implementation:

1. Stop. Do not write the code.
2. Name the established decision and where it is recorded.
3. Grill: ask why it should change, what the established path fails to do, and what the change costs. At most 3 questions.
4. Ask the user to rethink: keep the established path, or supersede it deliberately.
5. Proceed only after an answer. If the decision is superseded, record it first: append a dated decision-log entry, or add an ADR for a hard-to-reverse call. Never rewrite history.

A change of structure asked for in the middle of a PR (a class moved, an interface reshaped, an endpoint moved) is shown first as a before-and-after call tree in chat, and coded only after a one-word yes. One sketch replaces a round of refactor commits and their revert.

Applies to architecture, data layout, domain terms, the cycle itself and the coding standards. It does not apply to details the record does not cover.

## Tech routing (step 2)

| Issue touches | Skills |
|---|---|
| Any code | `ponytail`: reuse and simplify before adding code |
| Any C# under `apps/` or `libs/` | `backend-architecture` (which code type, which layer, which recipe), then `uncle-bob-clean-code`, `modern-csharp-coding-standards` |
| HTTP endpoints, contracts | `minimal-api` |
| External calls, retries | `resilience`; the API-call guardrails below override its retry advice |
| Storage, keys, access | `azure-table-storage`, `azure-key-vault`, `azure-rbac`, `lean-azure-infra` |
| Service boundaries, async flows | `microservices-architect` |
| Ask API, retrieval | `rag-architect` |
| Agent runtime | `multi-agent-patterns`, `context-optimization`, `evaluation` |
| React | `vercel-react-best-practices`, `vercel-composition-patterns` |
| Module shape, testability | `codebase-design` |

Load a skill only when the issue touches its area. Each loaded skill costs context for the rest of the session.

## Token management

- **Context window:** keep steps 1 to 3 in one unbroken window, then `/clear` between issues. Each issue starts from the ticket, `GLOSSARY.md`, ADRs and this file, not from chat history.
- **Where memory lives:**
  - Durable decisions go in the repo: `GLOSSARY.md`, `docs/adr/`, `docs/ideation/decision-log.md`. They load only when relevant.
  - Working preferences live in the native memory index (`MEMORY.md`), which is small and loaded every session.
  - claude-mem is disabled: its startup injection cost about 23k tokens per session. Past-session history stays in `~/.claude-mem` and in the transcripts under `~/.claude/projects/`; re-enable the plugin only to search it.
- **Reads:** read the specific lines you need, not whole files. Search before reading.
- **Output:** short chat replies, normal prose in files and commits.
- **Tests:** single test files while iterating, the full suite once at the end.
- **Direct Anthropic API calls** (runtime features):
  - one attempt per call, no retries; runtime agent calls may retry only on 429 and 529, at most twice with backoff (D48);
  - a hard budget ceiling checked from the API's real `usage` field before each call;
  - the cheapest adequate model by default (Haiku 4.5 for mechanical work);
  - send only the field or page that is wrong plus the rule it broke;
  - never let an empty reply overwrite existing content.
- **AI cost comes first** (D50). AI is about 95% of Lantern's running cost at scale, so every story and plan that touches a model call states its cost per call and how it gets the most from each one:
  - reuse before calling: a stored result, a matching pre-written Q&A or a cached Answer costs nothing;
  - share the cache across Families: a stable prefix (tools, system prompt, then the Chapter) identical for every Family on that Chapter, with per-Family data after the last breakpoint, and nothing volatile (timestamps, ids) in the prefix;
  - keep outputs short and structured, since output tokens cost five times input on Haiku;
  - offline work goes through the Batch API;
  - log input, cached and output tokens per call, and check `cache_read_input_tokens` is not zero.
