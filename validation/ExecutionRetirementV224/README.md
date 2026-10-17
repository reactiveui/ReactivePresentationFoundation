# Bounded execution retirement v224

This helper retires only these four absolute directories under
`/workspace/ReactivePresentationFoundation`:

- `artifacts/hourly-regression-v3/pinned`
- `artifacts/content-focus-validation-v3/FocusedTests`
- `artifacts/xaml-exceptions-composed-v41/root-v41-run`
- `artifacts/xaml-exceptions-composed-v41/worker-v41-run`

Build and review this tool before freezing. Root executes it; preparation does not authorize a child agent to delete anything. No deletion has been executed during preparation.

```sh
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/ExecutionRetirementV224/ExecutionRetirementV224.csproj --nologo -v:q
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/ExecutionRetirementV224/bin/Debug/net10.0/ExecutionRetirementV224.dll freeze /workspace/scratch/retirement-v224-freeze /absolute/path/to/final-consumer-review.txt
```

The bundle must be fresh and outside the repository. Retain the printed
`BEFORE_SHA256` externally. Review the frozen targets, logical lengths, inventory,
and copied consumer evidence. The audit's approximate allocation counts are
858 files / 1,404,472,079 bytes (hourly), 174 files / 476,045,802 bytes
(focused), and 316 files / 131,046,378 bytes (combined Xaml runs).
These are review context, not forced expectations: freeze records actual file
lengths and SHA-256. `du` allocated/apparent directory sizes can differ from the
sum of file lengths. Investigate unexplained differences before deletion.

```sh
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/ExecutionRetirementV224/bin/Debug/net10.0/ExecutionRetirementV224.dll verify /workspace/scratch/retirement-v224-freeze BEFORE_SHA256_FROM_FREEZE
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/ExecutionRetirementV224/bin/Debug/net10.0/ExecutionRetirementV224.dll delete /workspace/scratch/retirement-v224-freeze BEFORE_SHA256_FROM_FREEZE
```

All recursive directory paths, file paths, logical lengths and SHA-256 values
are captured before mutation in `before.json`. The complete after inventory is
written to `after.json`; retain its printed hash externally. Files use durable
flushes. A deletion-start marker prevents implicit retries after partial failure.
Do not rebuild, alter frozen evidence, or change retained scoped files between
freeze and deletion. A mismatch requires investigation and a new reviewed freeze.

The immutable snapshot covers all three artifact parent trees (preserving every
sibling including CoverageGate, actor and actor.sha256), all three v9 host DLLs,
all 1009 v10 pinned files, and these durable historical evidence roots:

- `docs/validation/hourly-regression-2026-10-16-1620/records`
- `validation/ContentFocus/records` (including the independent root evidence)
- `validation/XamlReaderWriterExceptionsParity/records`

Those roots retain canonical observations, source hashes, metadata, coverage and
results. The snapshot checks their bytes and all additions/removals, and checks
the compiled helper hash and copied consumer review against the external before
manifest hash. It rejects links anywhere in a scoped tree or its ancestors.
After deletion it verifies the complete scoped inventory equals the before
inventory with exactly the four targets removed. Empty directories are recorded
and deleted without recursive deletion. A last-moment link, modified target or
unexpected entry rejects further deletion; previously deleted files cannot be
restored by this helper.

The root's consumer audit determines whether these historical execution copies
are unused. This helper preserves that review and all recorded evidence but does
not infer active-consumer safety from filenames. Exact historical binary replay
is retired by deletion; retained results and source hashes are historical evidence,
not a claim that deleted binaries remain available or can be recreated bitwise.
Unrelated active artifact trees are outside the helper's mutation allowlist.
