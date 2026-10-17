# Bounded execution retirement v237

Only `/workspace/ReactivePresentationFoundation/artifacts/hourly-regression-v10/pinned`
can be retired. Preparation performs no execution, build, test, git operation or
deletion. Root alone builds and runs this helper, with all build/run logs outside
the repository. Build it once, before freeze, using the supplied isolated project.

Two steps are required (substitute absolute external bundle and review paths):

```sh
dotnet /absolute/external/build/ExecutionRetirementV237.dll freeze /absolute/external/fresh-bundle /absolute/external/consumer-review.txt
dotnet /absolute/external/build/ExecutionRetirementV237.dll delete /absolute/external/fresh-bundle BEFORE_SHA256_FROM_FREEZE
```

`verify` can replace `delete` for a read-only guard check. Review the complete
machine-readable `before.json`, copied consumer review and printed hash before
executing. Supply that hash independently; do not rebuild between steps.
Freeze rejects any candidate except exactly 1009 files / 1462253677 logical bytes.
Every file and directory path, file length and SHA-256 in the bounded scopes is
frozen. The scopes include the complete v10 parent (all siblings), complete v11
parent, exact three v9 host dependencies, all current durable documentation and
the V224 historical evidence roots. Other repository trees are never mutated.

Before mutation, all scoped paths and hashes must still match, the compiled
helper and copied review must match, all 1021 v11 pinned files must agree with
`artifacts/hourly-regression-v11/pinned-before.sha256`, and all 50 durable records
must agree with `docs/validation/hourly-regression-2026-10-17-0313/records.sha256`.
Missing docs/receipt, unexpected counts, links in entries or ancestors, changed
bytes and added or removed entries reject execution. Every deleted file is
checked again immediately before deletion. Directories are removed only empty,
without recursive deletion. Concurrent repository mutation is unsupported.

Evidence is external and durably flushed. `deletion-started.json` blocks retry
after a partial failure; inspect partial state rather than bypassing this guard.
`after.json` must equal the complete before inventory minus the one exact target;
the v11 and durable manifests are checked again. `receipt.json` records completion,
counts and before/after hashes. Preserve these externally along with logs.

The new receipt supersedes only historical v10 pinned-retention protection.
Earlier historical documents and every other protection remain unchanged. Exact
historical v10 binary replay is retired; retained source hashes and results do
not imply those binaries remain available or can be recreated bitwise. Consumer
safety requires root's separately reviewed evidence, not inference by this helper.
