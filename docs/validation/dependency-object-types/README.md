# Dependency-object descriptor evidence

The unchanged genuine WPF-reference caller DLL has SHA-256
`d6b567f32801040524c9d1105ae3d1f604e2f97f9d91b304a0eda356faf11230`.
It was compiled before product edits against the installed
`Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0/WindowsBase.dll`.
Only public metadata and XML documentation were used to define the contract.

`before-results.jsonl` records the real failures against the frozen
`wpf-extensibility-products/final-007/products` runtime (18 DLL/PDB/XML files).
`after-results.jsonl` records the same caller against that same closure with
only rebuilt `RPF.WindowsBase` and `WindowsBase` facade products replaced.
The additional ReactiveUI runtime dependencies are identified in the before
product manifest. The public-reference contract method returns marker 31.

The C# host exits 1 on the expected unsupported baseline and 0 on the completed
feature. New unsupported paths have no baseline allocation result; their
absence is not a performance improvement. Ordinary construction, property
reads and type-based metadata lookup provide directly comparable allocation
measurements. Timing observations are not benchmark rankings.

The host explicitly loads the facade in a named assembly-load context. An
initial attempt to preload it in the default context collided with the .NET
runtime's WindowsBase facade; no product behavior was inferred from that host
setup failure. Initial isolated build attempts without an explicit target
framework were rejected for missing frozen references, and strict analyzers
rejected initial test style. Only the final strict build/test runs described
here validate the final source.

`files.sha256` covers the curated textual evidence. Binary artifacts remain in
the ignored execution artifacts directory; the SHA-256 product manifests
identify their exact bytes. The canonical public type declaration is recorded
in `reference-type.json`. Native Windows/macOS execution and native WPF timing
comparisons were unavailable on this Linux host.

Final isolated strict builds succeeded with zero warnings/errors:
`RPF.WindowsBase` (9.13 seconds), the facade (11.06 seconds), and the test
module (9.33 seconds). The compiled test module completed all 143 cases
(137 existing plus six new) with zero failures/skips and exit 0. These are
isolated foundation results; the orchestrator separately validates the merged
product closure before publication.

The existing C# public-metadata scanner also reports an exact match for the
new descriptor: 12 canonical declaration rows, 12 candidate rows, no missing
or additional rows, and matching base, interface, type shape and assembly
forwarding. `audit-inputs.json` and `audit-execution.json` identify the exact
isolated products and confirm that no Microsoft implementation bodies were
read or executed. The broad missing-type inventory changes from 1,555 to
1,554 for this isolated addition; this measures type presence, not overall
WPF feature completion.

## Current composed integration

The [root integration](root/README.md) preserves main parent `bc1c0a378514613b8ddf4792aff23d00b4f1ba38`, rebuilds the affected products strictly and passes 1,801 Linux tests. The [independent review](root-independent/README.md) checks canonical declarations, annotations, private implementation ownership, the unchanged genuine caller and a freshly built actual RPF SDK project. The historical candidate/nullability projects above use direct pinned references; they are not relabeled as actual SDK builds.
