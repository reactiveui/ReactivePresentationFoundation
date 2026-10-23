# Reproduce the source-derived oracle

Copy this folder to a standalone directory outside the repository so the harness
does not inherit RPF's product analyzer/build configuration. With a .NET SDK that
supports net10.0, run:

```sh
dotnet run --project oracle.csproj -c Release -- .
dotnet run --project compare.csproj -c Release -- /absolute/path/to/WindowsBase.dll
```

The first command extracts numeric source from the archived pinned snapshots.
The second requires an RPF product DLL built from the changes under validation.
A nonzero result means a difference or missing multiplication-state coverage.
See `Provenance.cs` for source paths, extraction boundaries, sampling and numerical
comparison rules. The original WPF MIT license notices are retained in snapshots
and generated source. The harness does not execute Windows WPF binaries.

Archived source has normalized line endings and trailing whitespace; numeric
source bodies and license notices are preserved. The archived results were
produced from the same numeric source before this whitespace normalization.

A standalone replay from these archived normalized files also passed extraction
and all 586,146 checks. See `replay-extraction.txt` and `replay-results.txt`.
