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

## Mandatory durable handoff

Read [.agents/README.md](.agents/README.md). At every session start, list the queue and claim a ready item before editing. Use a unique owner and save its returned token. Heartbeat with `renew` at least every ten minutes; expired leases require a new claim. Edit and commit only your task's owned files, preserve other agents' changes, and never blanket-stage the tree. Coordinate explicit disjoint sub-agent scopes under the parent's claim.

After each tested implementation commit, read and update the next actions. Use `checkpoint` with the full implementation SHA, summary, exact test evidence and explicit remaining actions while the task is partial. Use `complete` only when its acceptance criteria are satisfied. Commit the tracked queue handoff separately; do not recursively checkpoint handoff-only commits. After completion, claim the next ready item before more implementation edits. Initial installation of this coordination tool is the bootstrap exception: it cannot claim through a tool that does not exist yet. The tool never automatically commits or pushes. Local linked-worktree locks do not guarantee cross-machine coordination: sync and reconcile shared remote claim records before distributed work. Treat memory and stale build caches as hints; verify current source and scoped tests, and never claim full WPF/native AOT support from a partial cohort.
