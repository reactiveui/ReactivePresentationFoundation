# Repository agent instructions

- Always use the Cp-reactivememory-mcp-server MCP server with the Cp-reactivememory-mcp-server Skill (installed locally as `reactive-memory`).
- Always use the Mtpunittestmcp MCP server for tests with TUnit and only use TUnit assertions.
- Always use multiple sub agents with Reactive-multi-agent-mcp-server when relevant. Use GPT-6-Luna for small specific tasks that fit its context window; use GPT-6.1-Sol for all other sub agents.
- Always close sub agents after completion or failure.
- Always use relevant MCP servers when suited to the task; check for a related Skill.
- Always use Codexcomputerrun-mcp-server when interacting with Windows desktop applications.
- Pull requests follow https://www.conventionalcommits.org/en/v1.0.0/.
- Do not suppress an issue when correct code can fix it. Always ask the user which option to take.
- Prefer composition over inheritance.
- Match the WPF public API exactly, except for explicitly additional RPF features. Implement changes in C#, preferring Native AOT-compatible code, and add tests for new or changed behavior.
- Make all repository commits to `main` until full WPF parity is reached.
- Use unsigned commits.
- Avoid using Python or Node.
- Work and verify on Linux; do not use GitHub Actions for local verification.

## Mandatory durable handoff

Read [.agents/README.md](.agents/README.md). Pull the latest upstream changes, list the queue and confirm a claim on a ready item before editing. Use a unique owner and save its returned token. New claims use four-hour leases with the updated client; the published `expiresUtc` is authoritative. Routine renewal is unnecessary: renew before expiry only if the work needs more time. Expired leases require reconciliation and a new claim. Edit and commit only your task's owned files, preserve other agents' changes, and never blanket-stage the tree. Coordinate explicit disjoint sub-agent scopes under the parent's claim.

Implement and test the claimed work, create and publish unsigned commits, then release the claim and repeat with the next task. For a partial handoff, use `checkpoint` with the full implementation SHA, summary, exact test evidence and explicit remaining actions before release. Use `complete` only when its acceptance criteria are satisfied; completion releases the claim. Publish the tracked queue handoff separately; do not recursively checkpoint handoff-only commits. Initial installation of this coordination tool is the bootstrap exception: it cannot claim through a tool that does not exist yet. The tool never automatically commits or pushes. Local linked-worktree locks do not guarantee cross-machine coordination: synchronize with the shared authority and respect its live claims. Treat memory and stale build caches as hints; verify current source and scoped tests, and never claim full WPF/native AOT support from a partial cohort.

## GitHub queue authority

The user has confirmed that participating clients and their legacy claims and handoffs have been reconciled. Parallel agents may work on disjoint scopes once each has a confirmed live claim under the GitHub-backed workflow described in [.agents/README.md](.agents/README.md). Use current clients, synchronize with the authority, and preserve other agents' claims and handoffs. If a new reconciliation warning, stale client, or uncertain ownership is detected, stop affected work and reconcile the evidence before proceeding. Local locks do not provide cross-clone exclusion.

Prepare each transition, explicitly create an unsigned queue-only commit with the prepared authority tip as its sole parent, publish it with an expected-tip compare-and-swap push, and confirm its operation ID and publication commit SHA against the authority. Preparation grants no lock; confirm a live claim before editing. Synchronize before implementation commits, publish the tested implementation before checkpoint or completion, and publish the tracked handoff separately without recursively checkpointing it. The coordination tool never automatically commits or pushes. Keep tokens private and clocks synchronized; leases cannot fence bypassing clients or arbitrary Git writes.
