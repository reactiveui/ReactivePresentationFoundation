# Durable work queue

Start each session at the repository root with `dotnet run tools/AgentWork.cs -- list`, then claim before editing:

After updating this tool or its BuildTools dependency, run `dotnet run --no-cache tools/AgentWork.cs -- list` once to rebuild the file-based application's dependency cache. Ordinary commands can then reuse it. Contention regressions prepare one fresh CLI build before launching simultaneous `--no-build` processes.

```powershell
$owner = 'session-' + [guid]::NewGuid().ToString('N')
dotnet run tools/AgentWork.cs -- claim-next $owner
# Or select a specific ready item:
dotnet run tools/AgentWork.cs -- claim $owner compiled-bindings
```

Save the returned token privately for this session. Every claim lasts 30 minutes. Renew at least every ten minutes while working, including during long tests. Renew/release/checkpoint/complete require the same owner and token. An expired claim cannot be renewed: acquire a new claim and reconcile any previous work first. Never steal an unexpired lease. Disjoint tasks may run concurrently; overlapping path prefixes are rejected.

```powershell
dotnet run tools/AgentWork.cs -- renew $owner compiled-bindings $token
dotnet run tools/AgentWork.cs -- release $owner compiled-bindings $token
```

Implement and test only owned files. Review the diff and stage explicit paths; preserve other agents' changes. Commit the tested implementation first. Obtain its full SHA with `git rev-parse HEAD`. After every tested incremental commit, checkpoint partial work and its concrete remaining actions:

```powershell
dotnet run tools/AgentWork.cs -- checkpoint $owner compiled-bindings $token $implementationSha 'Typed runtime implemented' 'Exact tests, TFMs and results' 'Finish compiler generation; test native AOT fixture'
dotnet run tools/AgentWork.cs -- list
```

A checkpoint verifies the active lease, owner/token, commit ancestry and owned changed paths. It writes `lastCheckpoint` to the shared ledger and tracked item, including explicit `nextActions`, while retaining the lease and in-progress status. Commit that handoff separately; handoff-only commits do not require another checkpoint. Initial installation of the tool is a bootstrap exception to claiming before edits. Once all task acceptance criteria are satisfied, record completion:

```powershell
dotnet run tools/AgentWork.cs -- complete $owner compiled-bindings $token $implementationSha 'Implemented typed bindings' 'Exact test command, TFMs, passing counts and limitations'
dotnet run tools/AgentWork.cs -- list
```

Completion verifies that the commit exists, belongs to HEAD's ancestry and touches at least one owned scope. It records commit SHA, summary, test evidence and next ready work in `.agents/work-items.json`. Inspect and commit that tracked handoff separately, avoiding a self-referential commit hash. The tool never commits or pushes. Test evidence is an operator attestation; Git cannot certify test execution. Review that the implementation commit includes the actual work and only authorized changes.

The authoritative local claims and completion tombstones live in `git rev-parse --git-common-dir` under `rpf-agent-work/`. An exclusive `FileStream` lock serializes operations across processes and linked worktrees; durable JSON writes use flushed temporary files and atomic replacement. Tombstones override stale worktree manifests. If interruption occurs after recording completion but before updating the tracked queue, `list` shows the tombstone; reconcile its receipt into the tracked queue before the handoff commit. Never delete shared state merely to recover a lease.

Local locking does **not** coordinate separate clones or machines. Sync the branch and publish/reconcile claim commits on a shared remote before distributed work; use a central coordinator for strict distributed mutual exclusion. Do not infer remote exclusivity from this local tool. Environment overrides `RPF_AGENT_WORK_ROOT` and `RPF_AGENT_WORK_SHARED` are for isolated regression fixtures; normal sessions must not set the latter.

Seed follow-ups come from the desktop compatibility backlog and have explicit dependencies. Reassess their scope and freshness before claiming, especially after syncing main. Historical cache/memory receipts are scoped evidence and do not establish full WPF parity or native AOT acceptance.

Tracked statuses are `ready`, `in-progress`, `blocked` and `complete`. A manually blocked item stays held until its tracked status is changed; dependencies and scope conflicts can also make a ready item effectively blocked. Unknown statuses are rejected, including the misspelling `completed`. Queue IDs must be unique, priorities positive, scopes nonempty repository-relative path prefixes, and dependencies must exist without cycles. Invalid manifests fail before changing shared state.
