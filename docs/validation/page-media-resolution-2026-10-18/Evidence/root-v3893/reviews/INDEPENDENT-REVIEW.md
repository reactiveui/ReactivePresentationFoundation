# Independent PageMediaSize/PageResolution review v3884

## Verdict

**ACCEPT this corrected sealed composite for root G0–G9 execution after the exact live
QueryContinueDrag predecessor.** This is static admission only. No build, test, caller,
coverage, metadata tool, package, Windows execution, or final acceptance result was run or
claimed in this review.

V3873 had one fail-closed execution defect: `ROOT-COMMANDS.md` used `set -eu` while routing
managed commands through `tee`. Without Bash `pipefail`, the pipeline status came from
`tee`, so a failed build, focused run, candidate caller, coverage collection, metadata-tool
build, enum-tool build, or pack could let the command skeleton continue. V3884 changes the
shell declaration to Bash, enables `set -euo pipefail`, and points `rpf_packet` at this
corrected sealed directory. No product or test payload was changed.

## Static findings

- The pinned authority is dotnet/wpf commit
  `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, Microsoft.WindowsDesktop.App.Ref 10.0.13,
  and Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13. The source archive, source
  member, REF DLL/XML, runtime DLL, generated reference source, licenses, and enum authority
  records are hash-pinned. The v3873 seal rehashed successfully before this correction.
- `PageMediaSize` and `PageResolution` are exact public sealed direct-object carriers with
  the three canonical constructors apiece, canonical parameter names, three getter-only
  nullable value properties apiece, and one `ToString()` override apiece. Their three
  private fields preserve canonical names, nullable value types, mutability, and metadata
  order. Constructors store every input without validation or normalization. Formatting
  preserves current culture and the exact case-sensitive `Null` forms. Equality and hashing
  remain inherited object identity.
- These carriers require no resource table or satellite resource. Their observable text is
  the upstream hard-coded diagnostic form. The packet correctly adds no page-media resource
  file and makes no localization claim.
- The owner-local dependencies remain the exact `Int32` enums. `PageMediaSizeName` has 171
  literals with unique values 0 through 170 plus `value__`. `PageQualitativeResolution`
  has `Unknown=0`, `Default=1`, `Draft=2`, `High=3`, `Normal=4`, and `Other=5`, plus
  `value__`. The packet pins both REF and runtime contracts, retains declaration-ordered raw
  metadata comparison, and independently invokes the repository enum gate.
- The five focused tests cover all six constructors, omitted and supplied components,
  undefined enum values, signed integer extrema, finite floating extrema, infinities, NaN,
  negative-zero bits, every formatting branch, culture-specific decimal/negative signs,
  reference identity, and public/private shape. The two selectors each cover one whole new
  source with `ranges: null`. G5 requires nonzero line and branch denominators, at least
  98.00% for each source, and a coherent single-report negative that clears only
  `PageMediaSize.cs` while leaving the `PageResolution.cs` receipt unchanged.
- G2–G4 separately bind Release owner builds, the five focused tests, and the typed candidate
  caller to `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The genuine caller compiles only
  against the pinned 10.0.13 REF and is never executed. The shared caller exercises six
  constructors, six getters, and two `ToString` calls; its fourteen selected MemberRefs are
  compared for every candidate caller.
- G6 covers REF, runtime, four standalone actors, and four package actors. It retains twenty
  carrier extracts, the corresponding enum extracts, raw rows/blobs, decoded public
  contracts, runtime private-field contracts, actor identities/MVIDs, suppression absence,
  and mutation-sensitive comparisons. Struct layout is correctly N/A; both classes must
  remain auto-layout with no `ClassLayout` row.
- G7 requires one byte-identical DLL/XML pair for every target and the exact sorted 17-path
  package: eight target assets plus nine package-level assets. It rejects PDBs, reference
  substitutes, duplicate owners, upstream archives, and extra paths, and binds the README,
  licenses, NOTICE, icon, nuspec description, and four target groups.
- Phase A has twelve exact destinations. Phase B has four result-bound documents and four
  navigation replacements. Current state pins match main
  `c08d5b7d6a45e221535ad25fd19b6bd2573a7057` plus the live QueryContinueDrag files and
  navigation preimages. Page-media navigation follows QueryContinueDrag where the two
  candidates co-occur. The frozen JSON worklist remains unchanged.
- PacketIntegrator checks exact HEAD, state pins, source/preimage hashes, absence, ordinary
  modes, symlinks, map order, and a byte-hashed porcelain status guard. It snapshots every
  dirty path outside the exact phase destinations before and after each integration. Phase B
  additionally rejects pending/control page-media text and requires final result naming.
  G9 seals every evidence file, force-adds ignored receipts, and proves index/working-byte
  equality for every evidence and integrated path before independent PASS.

## Remaining execution boundary

Root must still execute and independently review every G0–G9 receipt. Expected results in
the templates are not actual evidence. Any warning, failed or skipped test, coverage below
98%, zero branch denominator, malformed negative, metadata or enum drift, emitted
suppression/nullable attribute, package-path difference, stale predecessor or dirty-state
guard, untracked receipt, unresolved link, or pending publication text rejects the slice.

The bounded result may cover only managed metadata, stored-value behavior, observed culture
formatting, the TFMs actually executed, caller compatibility, and inspected package
contents. It cannot establish printer, PrintTicket, PrintCapabilities, Print Schema, XPS
backend, spooler, driver, native Windows, signing, or whole-WPF behavior.
