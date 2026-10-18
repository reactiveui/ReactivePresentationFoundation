# InternalTypeHelper abstract contract v1858

This fixture verifies canonical
`System.Windows.Markup.InternalTypeHelper` directly in the existing WindowsBase
facade. It has one protected parameterless constructor, five protected internal
abstract methods, `EditorBrowsable(Never)`, an Object base and oblivious reference
signatures. Rank174 of frozen1711 records six declared rows. The actual source,
schema and generated output were searched before drafting; no type existed.
There is no new owner substitution, forwarder or metadata normalization.

This is an extensibility contract. Its consumer supplies all five method bodies.
The fixture records dispatch and exception identity in a consumer-owned subclass;
it does not implement or certify a markup engine, BAML reader, internal reflection
access policy, code generator or generated-helper integration. Nothing in the
production class implements those behaviors.

The empty protected constructor is one executable production body. Its whole
source file requires >=98% line and branch coverage from the actual product DLL
and PDB. The verified whole-file gate reports 2/2 lines (100%) and 0/0 branches
(N/A). Abstract slots have no bodies;
consumer override coverage is not product coverage. `BODY-SCOPE.json` declares the
scope and `coverage-manifest.json` selects the entire source file without ranges.

## Root-owned verification

Do not build or test in the live checkout. Copy this fixture and product source to
root's isolated composition. The steps below remain the verification procedure;
the evidence section records executed
results. Preserve all outputs and exit statuses in a new root evidence directory.

1. Build normal product source with strict repository diagnostics. Keep this
   class in `src/RPF.WindowsBase.Facade`. Seal the physical eight main assemblies
   as basename-only `CANDIDATE-SHA256SUMS`, independently of baseline1833 hashes.
   Preserve DLL/PDB/source hashes and MVIDs before execution and after restoration.
2. Build `Metadata/Metadata.csproj` with the installed SDK11/runtime11. Run
   `baseline /tmp/recovery-v1833-actor` against the eight actual baseline files.
   The embedded pins match `source/BASELINE-SHA256SUMS`. A baseline cannot replace
   any candidate assembly. Do not reinterpret its hashes as future output pins.
3. Set `OFFICIAL_DESKTOP_REF` to the genuine WindowsDesktop10.0.13 `ref/net10.0`
   directory and `OFFICIAL_CORE_REF` to the genuine NETCore10.0.13 counterpart.
   Run `extract <WindowsBase.dll> System.Windows.Markup.InternalTypeHelper`
   separately for the official DLL and physical candidate closure. Retain both
   fresh raw JSONs. `compare <official.json> <candidate.json>` must pass complete
   raw contract equality: owner, constructor, all public/protected/protected
   internal/private protected visibility, attributes, nullable encodings and
   effective nullability, parameter names/modifiers/defaults, exact arrays,
   inheritance, flags and virtual slot details. No schema fields are suppressed.
   The preparation-only `source/official-metadata.json` records the earlier read;
   fresh extraction from this fixture adds private protected visibility filtering.
4. Run `pe <official WindowsBase.dll> reference` and `pe <candidate WindowsBase.dll>
   candidate`. The PE gate checks canonical10.0.0.0 identity/token, one direct
   definition, all six method rows including nonpublic members, precisely five
   FamORAssem abstract methods with RVA0 and one protected parameterless ctor.
   Both official and candidate ctor IL must only
   invoke Object construction and return, with no locals or exception regions.
5. For each metadata control run `control <official.json> <control.json> <kind>`
   and compare with the official JSON. Every semantic control below must fail
   comparison; `whitespace` must pass. Each comparison also mutates every leaf
   and array cardinality to prove strict structural comparison. Keep the raw
   control outputs and comparer receipts. Control kinds:
   `owner`, `base`, `type-flags`, `inheritance`, `abstract`, `missing-method`,
   `extra-method`, `attribute`, `nullable`, `flags`, `parameter`, `return`,
   `protected`, `private-protected`, `ctor-access`, `ctor-missing`, `ctor-extra`.
6. Build `GenuineCaller/GenuineCaller.csproj` separately using
   `OfficialReferenceDirectory=<genuine WindowsDesktop10.0.13 ref/net10.0>`.
   The project checks exact four WPF DLL hashes and resolved paths, retaining
   `resolved-references.txt`; no candidate is a compile reference. Reuse the
   resulting caller DLL unchanged against the candidate. Three separate negative
   private compilations must fail: `DefineConstants=OMIT_ADD_EVENT_HANDLER`
   (CS0534 incomplete abstract implementation), `WIDEN_OVERRIDE_ACCESSIBILITY`
   (CS0507 cross-assembly protected override restriction), and
   `CALL_PROTECTED_FROM_UNRELATED_TYPE` (CS0122 protected call restriction).
   Keep normal caller artifacts separate so negative builds cannot overwrite them.
7. Build `CallerHost/CallerHost.csproj` with explicit isolated `CandidateDir`.
   Run plain and guard-only modes. ClosureGuard checks the eight required
   physical files, canonical WPF names/version/tokens, manifest cardinalities,
   each disk and loaded SHA256, and exact loaded path before dispatch. Reuse the
   unchanged SDK-compiled caller. It constructs the derived class and exercises
   every abstract slot with exact argument/result identity, unchanged original
   exceptions, and null argument pass-through: fifteen consumer dispatches.
8. Retain independent damaged-closure runs: remove each of the eight physical
   assemblies; duplicate an entry; corrupt a hash; add an unknown ninth entry.
   Every run must fail before dispatch. Preserve each mutation in a distinct copy,
   then restore the pristine positive and reverify all hashes.
9. Build `FocusedTests/FocusedTests.csproj` with the same explicit CandidateDir,
   genuine caller DLL and actual physical closure. Run the one TUnit test plain,
   then collect one unfiltered actual-product-DLL Cobertura report with the
   standard Microsoft code-coverage extension. The fixture validates the actual
   loaded canonical WindowsBase path and five bodyless abstract methods, then
   invokes the SDK-derived consumer and actual production ctor. Use the existing
   `validation/ChangedCodeCoverage` gate with this `coverage-manifest.json`, the
   composed source root and a fresh receipt. Require >=98% lines AND branches for
   the whole `src/RPF.WindowsBase.Facade/InternalTypeHelper.cs`. No exclusion,
   method filter, merged synthetic report or selected line-range denominator is
   permitted. If zero branches are reported, retain 0/0 rather than inventing
   branch observations. Retain raw coverage, matching PDB identity/checksum,
   loaded module records and exact post-collection restoration. Coverage
   instrumentation may alter runner hashes while active; the uninstrumented
   closure guard and before/after seals remain independent required evidence.

## Verified isolated results and remaining controls

Root's retained strict facade/framework logs (`/tmp/markup-contracts-v1880-{facade,framework}-strict.log`) report successful builds with zero warnings and errors. The genuine-reference caller and host build logs are `v1884`; the SDK focused-test build, eight-file pin check and caller-host process receipt are `v1886`. The host receipt reports exit 0 without timeout. These positive results do not establish the negative controls below.

`/tmp/markup-contracts-v1884-results/InternalTypeHelper-comparison.json` reports complete raw equality and rejects 257 leaf mutations and 118 cardinality mutations. Seventeen separate semantic metadata negatives were also rejected; whitespace passed (`v1908`).

`/tmp/markup-contracts-v1898-helper-official-pe.json` and `-candidate-pe.json` record canonical WindowsBase ownership, one constructor, five abstract methods and checked constructor bodies. The official reference is WindowsDesktop 10.0.13 WindowsBase.dll, SHA256 `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c`, MVID `0210c10e-3f40-4433-a8ae-b9ef829db0cb`. The candidate `/tmp/recovery-v1881-actor/WindowsBase.dll` has SHA256 `2e4a70be07742a665952d424ea873087e495b39a379b1ebc31c376cc8918e346`, MVID `ec8b1037-368c-4c91-bbcd-582c2ea7bf5c`.

The plain `v1890` and covered `v1895` focused executions each passed one test; `/tmp/markup-contracts-v1890-InternalTypeHelperContractParityV1858-plain/receipt.json` and `/tmp/markup-contracts-v1895-InternalTypeHelperContractParityV1858-covered/receipt.json` report exit 0 without timeout. The covered receipt includes a Contracts test-tree filter; the product Cobertura report was gated over the entire selected source file, without source-line ranges.

`/tmp/markup-contracts-v1895-InternalTypeHelperContractParityV1858-gate.json` passes the existing 98% gate for the entire product file (`ranges: null`), reporting 2/2 executable lines (100%) and 0/0 branches (N/A). This is product-constructor coverage, not consumer-override coverage. No branch observations are invented. The report SHA256 is `3D53B00EA14E01F6038729BD369D315CD8A49CD8F03D1E6A82DD5722D9A82991`, and the recorded source SHA256 is `EE52F296E95128903D31B7EBB210DA168126D4A5A181985D1CF2789BD1A3D6FE`. Aggregate module percentages use a different denominator.

All three external override/accessibility negative compilations produced the required diagnostics (`v1904`: CS0534, CS0507, CS0122). The pristine guard and fifteen damaged-closure negatives passed their acceptance conditions, with unchanged original DLL/PDB hashes (`v1906`). The [retained evidence](../../docs/validation/internal-type-helper-2026-10-18/README.md) includes these receipts and the shared source closure. These results do not establish a markup compiler, generated-helper integration or BAML support.
