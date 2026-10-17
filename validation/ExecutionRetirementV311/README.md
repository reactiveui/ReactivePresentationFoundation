# Bounded v11 execution retirement v311 — completed

The reviewed helper completed successfully on 17 October 2026. The durable [execution receipt](../../docs/validation/execution-retirement-2026-10-17-0440/README.md) records the outcome, preserved scopes, evidence hashes and the explicit process inspection limit. The current [hourly v12 report](../../docs/validation/hourly-regression-2026-10-17-0432/report.md) remains the retained runtime baseline.

The preparation history below describes the original HOLD state and its intended guards; the root build, audit, verification and execution were subsequently completed.

The only deletion target is the literal directory
`/workspace/ReactivePresentationFoundation/artifacts/hourly-regression-v11/pinned`.
Its frozen source expectations are **1021 files / 1463208790 logical bytes** and
the exact `pinned-before.sha256` manifest SHA-256
`0223ad94d7dcd64f8e09434a07c371ab7876fcc940d27e79b9a82177058c5d3b`.
The byte total was obtained by summing the actual regular files during source
preparation. Logical bytes do not establish physical reclaimed space.

Root builds once with intermediate and output paths outside the repository,
using the isolated project and .NET 10. Do not rebuild or modify helper source
between audit and execution. Illustrative commands (root chooses fresh external
paths and keeps build/run logs outside frozen scopes):

```sh
dotnet build /workspace/ReactivePresentationFoundation/validation/ExecutionRetirementV311/ExecutionRetirementV311.csproj -c Release -p:BaseIntermediateOutputPath=/absolute/external/v311-obj/ -p:MSBuildProjectExtensionsPath=/absolute/external/v311-obj/ -o /absolute/external/v311-tool
dotnet /absolute/external/v311-tool/ExecutionRetirementV311.dll --audit /absolute/external/fresh-v311-evidence /absolute/external/root-consumer-review.txt
dotnet /absolute/external/v311-tool/ExecutionRetirementV311.dll --verify /absolute/external/fresh-v311-evidence EXTERNALLY_REVIEWED_INVENTORY_SHA256
dotnet /absolute/external/v311-tool/ExecutionRetirementV311.dll --execute /absolute/external/fresh-v311-evidence EXTERNALLY_REVIEWED_INVENTORY_SHA256
```

Audit is read-only outside its fresh evidence directory. It captures complete
path/type/length/SHA-256 inventories, copies root's nonempty consumer review,
pins the compiled helper and review SHA-256, and prints `INVENTORY_SHA256`.
Root must review and independently retain that hash before `--execute`; the
helper does not derive execution approval by trusting a mutable inventory alone.
`--verify` repeats the guards without deletion.

The frozen preservation scopes are the entire v11 parent (therefore every old
log, receipt, source hash and provenance sibling survives), entire v12 parent
(including all 1021 pinned files / 1463887789 logical bytes), the exact three
v9 WindowsBase.Tests ReactiveUI DLLs, the complete durable v12 directory
`docs/validation/hourly-regression-2026-10-17-0432`, the prior v11 guide,
historical v224 record roots, this helper source, and these current accepted
actor/fixture/launcher/receipt roots:

- `/workspace/scratch/writer-services-v289`
- `/workspace/scratch/xml-markup-v289`
- `/workspace/scratch/xml-markup-v292`
- `/workspace/scratch/int32-conversion-v302`
- `/workspace/scratch/int32-conversion-v304`
- `/workspace/scratch/int32-conversion-v306`
- `/workspace/scratch/datagrid-length-v272`
- `/workspace/scratch/virtualization-length-v284`

The complete repository Frozen trees are also preserved:

- `validation/XamlObjectWriterActualV198/Frozen`
- `validation/XamlServicesActualV198/Frozen`
- `validation/XamlXmlMarkupParityV263/FrozenV270`
- `validation/DataGridLengthParityV239/FrozenV244`
- `validation/VirtualizationCacheLengthParityV253/FrozenV264`

All roots above are immutable accepted snapshots. Unrelated fresh focused work
is outside this inventory and is never mutated. Every deletion path must remain
inside the literal v11 pinned target; its parent is never a deletion candidate.
Links in scoped entries or ancestors, manifest changes, membership changes,
length/hash changes, missing durable report/receipt or bad durable record hashes
abort. The frozen v12 manifest is independently source-pinned to SHA-256
`0b52a8722239e366d58a449ce1ce816ee70ced3dc9c414257bac14c1fe9bd19f`.

Linux `/proc` inspection checks every live process command line, relative path
arguments, executable, cwd and open descriptors for the exact retiring path.
It tolerates a proven process exit/zombie and an individual descriptor that
closed with `ENOENT` after enumeration; a negative `readlink` result is checked
before decoding. An unreadable live same-UID process fails closed. Process scans
run during audit, verification, immediately before deletion, each 64-file batch,
and around the directory/final-preservation phase. Every file is hashed again
immediately before deletion. Directories are removed only when empty, using
nonrecursive deletion. Root must maintain consumer exclusion during execution;
process scans do not prevent new consumers from appearing between scans.

There are exactly two explicit UID-0 platform exceptions: dockerd PID 202/start
ticks 1197 and containerd PID 253/start ticks 1220. Their UID tuples and exact
command lines are pinned in source and frozen evidence. **Their cwd/exe/open
descriptors are unreadable and are not proven free of the target.** This is a
recorded limitation, not an all-process open-file proof. Any identity change,
missing daemon or other foreign-UID live process aborts. No process is killed.

`deletion-started.json`, `after.json`, `receipt.json` and `failure.json` use fresh
creation with durable flushes. Any existing start/failure/completion artifact
blocks execution. A failure may leave partial deletion: preserve evidence and
inspect the actual state; never retry with a fresh audit to erase that history.
Completion requires the full after inventory to equal the frozen inventory
minus exactly the v11 pinned tree, followed by v12/v9/durable checks again.

The completed root receipt supersedes only historical v11 pinned-retention
protection. See the [durable completion record](../../docs/validation/execution-retirement-2026-10-17-0440/README.md). Exact historical v11 binary replay is retired; all other historical
records and protections remain. Retained source hashes/results do not imply
bitwise reproduction of retired binaries. Consumer safety and durable guide
readiness require root's reviewed evidence; this helper does not infer them.
