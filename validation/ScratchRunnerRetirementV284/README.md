# Scratch runner retirement v284

**Final outcome:** the eight targeted historical runner trees are absent following a separately reviewed recovery. The original v284 execution began at `2026-10-17T04:16:20.796468Z`, deleted 842 files, then failed at `2026-10-17T04:16:47.8531729Z` on `/proc/448071/fd/19`; it remains a failed run with no success receipt. Recovery v296 completed at `2026-10-17T04:23:12.6771389Z` and removed the remaining 292 files. See the [durable outcome record](../../docs/validation/scratch-runner-retirement-2026-10-17-0423/README.md) for exact identities, hashes, preservation findings, and limits.

Preparation history: this v284 revision was rebuilt and audited before the original execution. Its original source, build evidence, frozen inventory, deletion-started marker, and failure evidence remain unchanged. The failed attempt is not reclassified as successful.

This isolated .NET 10 console tool permits only the eight literal historical runner directories in `Program.cs`: both runners in v245/v251, writer in v255/v269/v271, and services in v257. The original audit contained 1,134 files and 429,017,855 logical bytes. It froze recursive file lengths and SHA-256 plus directory membership for every affected version parent and all siblings, current writer-services-v275, and every existing scratch `xml-markup*`/`datagrid*` scope. Parents, actors, results, receipts, frozen inputs, fixtures, and launchers survived. Logical bytes are not a measure of physical space reclaimed.

After root builds the project to a separate tool output directory, invoke the resulting DLL:

```sh
dotnet /absolute/tool-output/ScratchRunnerRetirementV284.dll audit /absolute/external/new-evidence-directory
dotnet /absolute/tool-output/ScratchRunnerRetirementV284.dll --execute /absolute/external/new-evidence-directory REVIEWED_INVENTORY_SHA256
```

Evidence must be outside `/workspace/scratch`; audit requires a new directory and prints `INVENTORY_SHA256`. Root reviews the frozen inventory and supplies that exact SHA to execute. Execution rejects changed candidate files, preservation files, scope membership, tool binary, symlinks, matching `/proc` command/executable/cwd/fd references, and inaccessible live-process inspections except the two explicitly recorded platform daemons below. It rechecks each file and process state before deletion; directories are removed only when empty, never recursively. Audit does not authorize execution itself.

The task runs as UID 1000 and cannot inspect the root platform daemons' cwd, executable link, or descriptors. The helper permits precisely these pinned exceptions, requiring all four UID fields to be 0 and the complete NUL-delimited command line to match exactly:

- PID 202, start ticks 1197: `/usr/local/bin/dockerd --host=unix:///var/run/docker.sock --pidfile=/run/codex-docker/dockerd.pid --exec-root=/run/codex-docker/exec-tui5ixs3 --storage-driver=vfs --group=agent`.
- PID 253, start ticks 1220: `containerd --config /run/codex-docker/exec-tui5ixs3/containerd/containerd.toml`.

These are the existing Docker service processes; their pinned command arguments identify platform service state outside the retirement trees. This bounded exception accepts their uninspectable cwd/exe/fd as an explicit limitation. It does **not** establish that all processes' open descriptors are free of retiring paths. Any other foreign-UID live process, altered daemon identity, missing expected daemon, or unavailable UID/start-tick/command evidence stops the helper. Same-UID task processes still require full cwd/exe/fd inspection and relative command argument resolution. Both exceptions still pass the command target guard. Daemon identities are checked repeatedly, frozen before and after audit, compared on every execution process check, and recorded before and after retirement in the receipt alongside the limitation. The exception cannot silently expand to a restarted daemon.

Preserved scopes also include the complete `/workspace/ReactivePresentationFoundation/artifacts/hourly-regression-v11/pinned` tree and the three required files in `artifacts/hourly-regression-v9/pinned/RPF.WindowsBase.Tests`: `ReactiveUI.Primitives.dll`, `ReactiveUI.Primitives.Core.dll`, and `ReactiveUI.Disposables.dll`. Missing or changed retained inputs fail validation.

`inventory.json` schema version 2 includes both platform identity snapshots and the explicit inspection limitation, and is never overwritten. `deletion-started.json`, `after.json`, and `receipt.json` record execution; a failure after deletion begins writes `failure.json` and blocks automatic retry. A successful receipt confirms all captured survivors have identical paths, types, lengths, and SHA-256. Logical bytes are not a claim about physical space reclaimed. Filesystem and process checks cannot eliminate a concurrent writer race: root must keep consumers of retiring paths stopped throughout execution. Active changes to any preserved scope intentionally fail validation.
