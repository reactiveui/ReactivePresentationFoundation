# Failed Ribbon consumer cache retirement V378 — SOURCE PREPARATION ONLY

This directory prepares a small guarded C# helper. It has not been built, tested, audited, verified or executed by the preparer. No cleanup is claimed. Root alone reviews, builds and runs it, retaining independent review and command/exit logs outside the frozen scopes. Based on [V373](../ScratchDuplicateAuditV373/README.md) and the bounded inventory/process approach in [V344](../ClipboardNativeRetirementV344/README.md).

The only deletion targets are these literal roots; no target path can be supplied by arguments or inventory:

| Literal target | Required files | Required logical bytes |
| --- | ---: | ---: |
| `/workspace/scratch/ribbon-consumer-v350-run02/packages` | 1,026 | 184,447,309 |
| `/workspace/scratch/ribbon-consumer-v350-run03/packages` | 1,026 | 184,447,309 |
| Combined | 2,052 | 368,894,618 |

Every target file must have an identical length and SHA-256 at the same relative path below `/workspace/scratch/ribbon-consumer-v350-run04/packages`. Any missing or different copy fails audit/verify/execute. Each of the thirteen cached nupkg files per target must also match its literal retained original archive in the actual product feed or `/workspace/toolchains/nuget`. This permits a later separately prepared restore; historical manifests still name the removed cache paths. **Direct replay using the original run02/run03 cache paths is retired.** Preserved original archives do not establish the same cached replay or extraction state. Logical bytes are not a measurement of physical storage recovered.

Run04's complete tree, including its entire package cache, remains a survivor. The exact `post-inputs.json` SHA-256 is pinned to `e4021c0ebeafee63cb655088f9520aef4e6640c66873c7ca633c0e2e120fb726`. Its status must be `IMMUTABLE_INPUTS_PASS`, matrix `COMPLETE_28_CASE_PROFILE`, required/completed counts both 28 with no missing cases, twenty product packages, and product acceptance `HOLD`. This cleanup does not upgrade product, native Windows, signature or release acceptance.

Audit freezes full recursive entries, including directories, paths, types, modes, ownership, file lengths and SHA-256, for the entire run02/run03/run04 roots, this helper directory including its built closure, `validation/RibbonConsumerV350`, `validation/ScratchDuplicateAuditV373`, `artifacts/ribbon-consumer-v350`, `artifacts/packages`, and the six explicitly listed fallback original nupkg files. Thus failed consumer source/bin/publish/logs/receipts and all other run siblings are retained. It does not snapshot unrelated toolchain cache contents or the entire repository. See the literal `Scopes()` and `originalArchives` in `Program.cs` for the bounded scope. Symlinks/special entries/linked ancestors fail; retiring regular files with multiple hard links fail. Complete scope inventories are compared again before execution and after cleanup; no survivor is silently repinned.

The external fresh audit bundle contains `inventory.json` and a copied root review. Inventory binds the executing Release helper PE SHA-256, a canonical source SHA-256 over all five helper source files, exact roots/scopes, frozen completion receipt, both process observations, all entry inventories and every copy proof. Root must inspect and approve the actual inventory SHA-256 outside the helper. Verify/execute require that SHA-256 and match current before bytes and tool/source identities. Source/build changes after audit invalidate approval. Audit and verify perform no retirement deletion. Execute rechecks the entire inventory and process state, creates `pre.json` and a durable `deletion-started.json`, deletes only individually checked target files and then empty target directories without recursive deletion, and writes `post.json` plus `receipt.json` only after full keeper/survivor and target-absence guards. A failure produces `failure.json` when possible. Preserve partial-state evidence and do not retry an already started bundle; interrupted cleanup requires separate review/recovery.

Process checks require task UID 1000, inspect all live same-UID argv/start/UID/cwd/exe/open descriptors and environment target references, resolve ordinary relative values against cwd, and fail closed on inaccessible live processes. Environment contents are not written into evidence; only their SHA-256 and length are retained. References to either target fail even if they are merely historical text in a live command/environment. Avoid putting target path literals in the shell command that launches the helper. Closed-descriptor/disappearing-process races are handled narrowly; changed process identities fail. The only foreign-UID exceptions are the exact UID-0 platform daemons PID 202/start 1197 and PID 253/start 1220 with their literal pinned argv. Their cwd, exe, descriptors and environment remain **UNPROVEN** free of target references; the exception does not mean inspected or safe. No permission workaround is used. Sequential observations are not atomic, cannot lock out new consumers, and do not prove memory mappings without open descriptors, alternate namespaces/path aliases, scheduled/future consumers or a global absence of references. Root must maintain consumer/writer exclusion throughout review and execution and explicitly accept this limited exception.

Root's review must contain these exact attestation lines, with supporting assessment of retained historical references and future consumer exclusion:

```text
V378 consumer exclusion maintained
V378 cached-path direct replay retired
V378 UID-0 visibility limitation accepted
V378 complete run04 keeper retained
```

Example commands for root after source review (the preparer must not run them). Keep the review and build/audit/verify/execute logs outside every inventoried scope; choose a fresh bundle. The helper's PE location is deliberately fixed to the Release path below. Run as the normal task UID, not UID 0.

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
v378_repo=/workspace/ReactivePresentationFoundation
v378_project="$v378_repo/validation/ConsumerCacheRetirementV378/ConsumerCacheRetirementV378.csproj"
v378_tool="$v378_repo/validation/ConsumerCacheRetirementV378/bin/Release/net10.0/ConsumerCacheRetirementV378.dll"
v378_review=/workspace/v378-root-review.txt
v378_bundle=/workspace/v378-retirement-inventory
# First write the substantive review with the four required attestations.
dotnet build "$v378_project" -c Release -m:1 -p:UseSharedCompilation=false \
  -p:TreatWarningsAsErrors=true --disable-build-servers
dotnet "$v378_tool" --audit "$v378_bundle" "$v378_review"
sha256sum "$v378_bundle/inventory.json" "$v378_tool"
# Independently inspect complete inventory, copies, process limitations and root review.
# Set the literal approved SHA-256 from that reviewed inventory (never auto-approve).
v378_approved_sha=REPLACE_WITH_REVIEWED_INVENTORY_SHA256
dotnet "$v378_tool" --verify "$v378_bundle" "$v378_approved_sha"
# Root executes only after successful review/verify and maintained consumer exclusion.
dotnet "$v378_tool" --execute "$v378_bundle" "$v378_approved_sha"
```

Do not edit this README, any frozen source, evidence, helper output or inventoried survivor between audit and execution. Do not redirect logs into these scopes. Retain the external inventory, approved SHA-256, source/PE identities, review, all operational logs and final receipt together. This preparation neither authorizes wider deletion nor makes a completed retirement claim.
