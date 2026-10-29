# Durable work queue

`origin/main` is the shared authority for `.agents/work-items.json`. The user has confirmed that participating clients and legacy handoffs were reconciled. Agents may work in parallel on disjoint scopes after each has confirmed a live claim; use the current client and synchronize with the authority. If a stale client, conflicting claim, missing handoff, or reconciliation warning is discovered, stop the affected work and reconcile it before relying on ownership. One clone cannot inspect another clone's private ledger. Never discard legacy state to bypass a reconciliation warning. Unreconciled active local claims or handoff evidence block new remote preparations; `list` remains available to show the warning. Superseded checkpoint evidence is checked against the complete available history of the observed authority tip. The exact receipt must be introduced in a historical queue, absent from each parent queue, and its implementation commit must be an ancestor of that publication. Shallow or unavailable history, invalid objects, queue snapshots over 8 MiB and timeouts fail closed; do not delete the ledger to bypass a warning.

### Explicit historical checkpoint reconciliation

When an old checkpoint cannot be proven from authority history, a repository authority operator may publish an additive, append-only historical witness in `.agents/work-items.json` after independently reviewing the original evidence. Under `coordination.legacyCheckpointEvidence`, each witness has exactly these five fields: `id` (task ID), `classification` (the literal `historical-branch-checkpoint`), `sourceBranch` (the exact historical source branch name), `sourcePublication` (the full 40-character commit SHA that published the checkpoint), and `receipt` (an unchanged copy of the complete legacy checkpoint receipt). Do not add fields, rewrite prior witnesses, or replace any queue claims, checkpoints, completions, or handoffs while adding one. This is an operator attestation, not a capability or proof by itself.

Before adding a witness, verify that the named source branch exists on the configured remote, that `sourcePublication` is reachable from its current tip, and that this commit's queue contains the exact task checkpoint receipt and its implementation commit is an ancestor. The source branch must remain reachable and available from the remote for future verification. If the branch or objects are unavailable, the SHA is invalid, or any provenance check fails, stop and fail closed; never infer that the implementation is on `main` or invent a `main` ancestry link. The verifier rechecks the source tip around inspection and rejects unstable or unverifiable evidence.

Receipt matching requires the same complete set of fields and values. Only the top-level `recordedUtc` and `completedUtc` values may use different spellings for the same instant, and both values must be ISO timestamps with an explicit `Z` or numeric timezone. Every other value must match exactly. Keep private ledger files, claim tokens, receipt secrets, and other private capabilities off the shared authority; publish only the reviewed witness fields and public historical receipt.

The evidence publication is an explicit operator action, not a prepared transition: publish it as a separate queue-only commit against the observed authority tip using compare-and-swap, and verify the published commit and preserved queue state. There is no evidence-specific `confirm` operation. After publication, run `dotnet run tools/AgentWork.cs -- list` and review the reconciliation result. Continue only through the normal `prepare`, exact queue-only commit publication, and `confirm` workflow below. A successful reconciliation does not upgrade other clients or make the protocol safe against clients that still ignore remote claims. If such a client or unreconciled evidence is discovered, stop the affected work and reconcile it before relying on the protocol.

Start each session at the repository root with `dotnet run tools/AgentWork.cs -- list`, then claim a ready item before editing. After updating this tool or its BuildTools dependency, run `dotnet run --no-cache tools/AgentWork.cs -- list` once to rebuild the file-based application's dependency cache. Ordinary commands can then reuse it. Contention regressions prepare one fresh CLI build before launching simultaneous `--no-build` processes.

This assistant signs its own commits non-interactively. Other agents may use the same setup, but unsigned external commits must remain compatible and signing is not a blocking policy for them. Sessions under the same Windows user normally inherit that user's global Git configuration. Another machine or account that chooses to sign can use its own passphrase-free SSH signing key registered as a signing key on GitHub; do not copy another user's private key. Configure that account's `gpg.format` as `ssh`, `user.signingkey` to its signing key, `commit.gpgsign` as `true`, and `gpg.ssh.allowedSignersFile` to an allowed-signers file that permits local verification of the relevant public keys and identities. Verify signing works without prompting.

Each claim, renewal, release, checkpoint and completion requires all three steps below. The tool never commits or pushes; the agent explicitly publishes the queue handoff.

1. Prepare the transition. For example:

   ```powershell
   $owner = 'session-' + [guid]::NewGuid().ToString('N')
   dotnet run tools/AgentWork.cs -- prepare claim-next $owner
   # Or select a specific ready item:
   dotnet run tools/AgentWork.cs -- prepare claim $owner compiled-bindings
   ```

   Prepare reads the authority and returns an `operationId`, a private receipt and publication parameters. **Prepare grants no lock or ownership.** Keep the receipt and claim token private and do not edit on the strength of a prepared claim.
2. Explicitly create a commit containing exactly `publication.content` at `publication.path` and no other changed paths. Encode the content as UTF-8 without a BOM and write the blob with `git hash-object --no-filters -w` or equivalent raw standard input; never apply `autocrlf` or other clean filters. Confirm checks the exact queue bytes. Verify the authority tip matches `publication.expectedCommit` before creating the commit, and make that exact tip its sole parent. Publish it to `publication.branch` with an expected-tip compare-and-swap push. `publication.sha` is the queue blob at `publication.expectedCommit`, not the blob of `publication.content`; hash the exact prepared content to obtain and verify the new blob separately. This assistant signs its own commit non-interactively. Save the full commit SHA. Complete publication before `publication.validUntilUtc`. If the tip changes, prepare again against the latest authority; do not overwrite a competing update. If publication is uncertain or occurs after the deadline, reconcile it before retrying.
3. Run `dotnet run tools/AgentWork.cs -- confirm <operationId> <publicationSha>`. Confirm rereads the authority, verifies the queue-only publication and checks the operation and current state. Only a successful confirmation of a live claim establishes ownership; confirm a renewal before relying on the extended lease. Confirm every transition, including checkpoint, completion and release. If confirmation fails or ownership is uncertain, stop and reconcile before editing or publishing work.

Every claim lasts 30 minutes. Renew at least every ten minutes while working, including during long tests. Prepare renewal or release with the same owner, task ID and token, then publish and confirm as above:

```powershell
dotnet run tools/AgentWork.cs -- prepare renew $owner compiled-bindings $token
dotnet run tools/AgentWork.cs -- prepare release $owner compiled-bindings $token
```

An expired claim cannot be renewed: stop work, acquire a new claim and reconcile any previous work first. Never steal an unexpired lease. Disjoint tasks may run concurrently; overlapping path prefixes are rejected. Lease times use client clocks: keep clocks synchronized and allow for skew. A lease does not fence arbitrary edits or Git pushes, and all participants must follow the protocol; old clients and bypassing writers can still conflict.

Keep task scopes limited to the files or prefixes needed for one coherent unit of work. Split independent backlog work into separate ready items with disjoint scopes so other agents can claim them concurrently; avoid reserving entire test projects or unrelated subsystems. Preserve historical checkpoints and remaining actions when splitting. A claim snapshots its scopes, so never change an active item's scopes in place: checkpoint and release it first, then publish the reviewed queue update against the current authority tip. A blocked item records a hold but does not reserve its scopes; reconcile overlapping work before unblocking it.

Implement and test only owned files. Synchronize the checkout with the latest authority before creating implementation commits, preserving other agents' work. Review the diff and stage explicit paths; never blanket-stage the tree. Commit the tested implementation with a non-interactive signature and obtain its full SHA with `git rev-parse HEAD`. Publish that commit into `origin/main` history before preparing a checkpoint or completion; the tool verifies its ancestry and owned changed paths. After every tested incremental commit, prepare a checkpoint with its exact evidence and concrete remaining actions:

```powershell
dotnet run tools/AgentWork.cs -- prepare checkpoint $owner compiled-bindings $token $implementationSha 'Typed runtime implemented' 'Exact tests, TFMs and results' 'Finish compiler generation; test native AOT fixture'
```

Publish and confirm the checkpoint as a separate queue-only handoff commit using the three-step workflow. The checkpoint records `lastCheckpoint` and explicit `nextActions` while retaining the lease and in-progress status. Do not recursively checkpoint a handoff-only commit. Initial installation of the tool is a bootstrap exception to claiming before edits. Once all task acceptance criteria are satisfied, prepare, publish and confirm completion:

```powershell
dotnet run tools/AgentWork.cs -- prepare complete $owner compiled-bindings $token $implementationSha 'Implemented typed bindings' 'Exact test command, TFMs, passing counts and limitations'
dotnet run tools/AgentWork.cs -- list
```

The implementation commit must exist in local `HEAD` and authority history, change only owned paths and touch at least one owned path. The separate queue handoff records the commit SHA, summary and test evidence without a self-referential commit hash. Test evidence is an operator attestation; Git cannot certify test execution. Review that the implementation commit contains the actual work and only authorized changes. After completion, claim and confirm the next ready item before more implementation edits.

The local common-directory lock serializes linked worktree operations on a clone; it does not independently coordinate other clones. Environment overrides `RPF_AGENT_WORK_ROOT` and `RPF_AGENT_WORK_SHARED` are for isolated regression fixtures; normal sessions must not set the latter. Seed follow-ups come from the desktop compatibility backlog and have explicit dependencies. Reassess their scope and freshness before claiming, especially after syncing main. Historical cache and memory receipts are scoped evidence and do not establish full WPF parity or native AOT acceptance.

Tracked statuses are `ready`, `in-progress`, `blocked` and `complete`. A manually blocked item stays held until its tracked status is changed; dependencies and scope conflicts can also make a ready item effectively blocked. Unknown statuses are rejected, including the misspelling `completed`. Queue IDs must be unique, priorities positive, scopes nonempty repository-relative path prefixes, and dependencies must exist without cycles. Invalid manifests fail before changing shared state.
