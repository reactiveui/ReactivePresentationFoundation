# PageMediaSize/PageResolution root acceptance gates v3893

Every gate is mandatory and fail-closed. This packet is a static execution composite, not
an acceptance result. Root may claim only results backed by final tracked receipts.

## G0 — Packet, authority, predecessor, and user-dirty state

1. In this packet directory, run `sha256sum -c SHA256SUMS`. Require ordinary mode `0644`
   for every sealed regular file. `LINEAGE.tsv` identifies the absorbed base, review,
   documentation, v3816 composite, v3845 trackability controls, and independently accepted
   v3884 composite. `ACCEPTED-SHA256SUMS` binds the complete v3884 packet; the old packet
   paths are lineage and are not execution dependencies.
2. Require repository HEAD exactly
   `101a6779421b6f2a785809a47fc0b2271b42883e`. This is main after bounded acceptance of
   `QueryContinueDrag`. Require every exact `STATE-PINS.tsv` row, including the accepted
   QueryContinueDrag composition, result record, and navigation. Page media is ordered
   after that commit and must not modify its files.
3. Rehash every `authority/AUTHORITY.tsv` input. Stream
   `PrintConfig/PrtTicket_Public_Simple.cs` from the rehashed source archive and require
   SHA-256 `469cb15e...b0c9e5`; retain the command, output, member size, archive identity, and
   WPF commit. Require the physical REF/runtime identity
   `ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.
   The authorities are exactly Microsoft.WindowsDesktop.App.Ref 10.0.13 and
   Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13, not a later servicing substitute.
4. Capture `git status --porcelain=v1 -z --untracked-files=all` byte-for-byte and hash it.
   Preserve all pre-existing dirty paths. The C# integrator must receive that status hash;
   it refuses any drift and verifies that every dirty path outside its exact destinations
   remains byte-identical. Do not reset, clean, stash, checkout, or overwrite around a
   mismatch.
5. Run PacketIntegrator `check-a`. Any head, state pin, source seal, preimage, absence,
   mode, symlink, map-order, or dirty-state mismatch stops the slice for a new review.

## G1 — Exact phase-A integration and durable evidence root

Run PacketIntegrator `apply-a` with the same status hash used by `check-a`. It must apply
the twelve rows 010–120 in `INTEGRATION-MAP.tsv`: seven accepted product/test/package
files, two whole-file coverage selectors, and three caller files. Require its receipt and
post-copy hashes. No documentation or navigation row belongs to phase A.

Search evaluated compile inputs, generated sources, schemas, type forwarders, explicit
binary references, package inputs, and the fixture/caller graphs. Require exactly one
definition each of `System.Printing.PageMediaSize` and `System.Printing.PageResolution`,
both physical TypeDefs in `ReachFramework`. Retained guidance/authority must never compile.
The focused project may reference only the live owner for product code; the genuine caller
may reference only the pinned official REF `ReachFramework.dll`; the candidate caller may
reference only the live owner project.

Create exactly
`docs/validation/page-media-resolution-2026-10-18/Evidence/root-v3893/` with
`authority`, `configuration`, `integration`, `build`, `tests`, `callers`, `coverage`,
`metadata/standalone`, `metadata/package`, `package`, `documentation`, `reviews`, and
`final` children. Copy the phase-A receipt, status bytes/hash, seal output, maps, gates,
contract, authority pins, selectors, tool sources, and package-path template there. Keep
all later raw outputs under this root. Do not use an ignored directory name such as `bin`,
`obj`, `Release`, `Logs`, `artifacts`, or `TestResult*` inside the evidence path.

## G2 — Strict four-TFM owner and analyzer/suppression configuration

Use one reviewed restore, then build the owner separately in Release for `net8.0`,
`net9.0`, `net10.0`, and `net11.0`, with no restore during the four admitted builds. Use
`-warnaserror`, disable shared compilation/build servers, and retain stdout, stderr, exit,
binlog, SDK/runtime/package-lock identities, evaluated inputs, and the exact `Csc`
invocation for each target. Require zero warnings and zero errors.

For every target retain evaluated `DefineConstants`, `RunAnalyzers`,
`RunAnalyzersDuringBuild`, `TreatWarningsAsErrors`, `AnalysisLevel`, `AnalysisMode`,
`NoWarn`, warnings-as-errors/not-as-errors, editorconfig paths, analyzer paths, and effective
severity for `RCS1169`, `SST1424`, `SST1420`, `SST2241`, `PSH1223`, `SST1486`, and
`SST2249`. Reject analyzer disablement, global suppression, severity weakening, or a
token-equal `CODE_ANALYSIS` constant from the project, imports, environment, response file,
or compiler command. Source suppressions are conditional; only G6 metadata proves they did
not emit.

For each standalone actor record resolved DLL/PDB/XML paths, SHA-256, MVID, full assembly
identity, TFM, file length, source-document checksums, and binlog hash. Rehash all four
again after focused/caller execution. Only unchanged noninstrumented actors may proceed.

## G3 — Focused product execution on all four TFMs

Build and run `ReachPrintValueCarriersParityV3726.csproj` separately in Release on all four
TFMs against the matching admitted owner. Every run must discover and pass exactly these
five tests with zero failure, skip, retry, filter, timeout, or host error:

1. `MediaSizeConstructorsPreserveRawValues`;
2. `ResolutionConstructorsPreserveRawValues`;
3. `ToStringUsesCanonicalCurrentCultureForms`;
4. `EqualityAndHashingRemainObjectIdentityBased`;
5. `ShapeMatchesReferenceRuntimeAndSource`.

Retain machine-readable and human output per target. Bind the actually loaded
`ReachFramework.dll` path/hash/MVID/identity and PDB/source documents to the matching G2
actor. The tests must preserve all six constructor inputs, undefined enums, signed extrema,
negative/zero doubles, finite extrema, infinities, NaN, negative-zero bits, every omitted
path, all formatting branches, exact `Null` casing, current-culture formatting, and
inherited reference identity. They establish no printer or Windows backend behavior.

## G4 — Official-reference and four-target candidate callers

Build `GenuineCaller.csproj` once for net10.0 with `OfficialReferenceDirectory` set to the
pinned 10.0.13 REF directory. Its built-in target must record exactly one physical
`ReachFramework.dll`, hash `e0778034...e482`, and no RPF assembly reference. Retain the
resolved-reference list, compiler inputs, DLL/PDB/source hashes, AssemblyRefs, and selected
MemberRefs. Do not execute the official REF assembly.

Build and execute `CandidateCaller.csproj` separately on net8.0, net9.0, net10.0, and
net11.0. Each run must exit zero and report six constructors, six getters, two `ToString`
calls, the expected owner identity, and the exact matching G2 path/hash/MVID. Inspect the
candidate callers with the sealed C# `CallerMetadata` tool. Each must contain exactly the
same fourteen unique owner-qualified carrier MemberRefs as the official-reference caller:
six constructors, six getters, and two `ToString` calls, all scoped to `ReachFramework`.
Retain the complete caller AssemblyRef tables while allowing only expected framework
AssemblyRef version differences. The comparator must reject every selected-view leaf
mutation. Rehash `Caller.cs` once and require both projects compiled those exact bytes.

## G5 — Whole-new-file coverage and coherent rejection control

Collect one raw Cobertura report from the net10 focused project against the actual G2
net10 owner/PDB/source. Copy it unchanged to
`coverage/coverage.cobertura.xml`. Run the sealed repository
`ChangedCodeCoverage` helper twice against that same report: once with
`changed-lines-page-media-size.json`, once with
`changed-lines-page-resolution.json`. Each receipt must name exactly one complete source
with `ranges: null`, match its admitted source hash, contain at least one executable line
and a nonzero branch denominator, report at least 98.00% lines and 98.00% branches, and
have `passed: true`.

Run the sealed C# `CoverageNegative` tool against that exact positive report, selecting
`src/RPF.ReachFramework/PageMediaSize.cs`. It must create one fresh negative report and a
receipt proving only the selected source's execution counts/rates were cleared. Against
the negative report:

- the media-size helper invocation must exit 1 with a well-formed receipt, nonzero line and
  branch denominators, zero covered lines/branches, and `passed: false`;
- the resolution invocation must exit 0 and retain exactly the positive resolution
  numerators/denominators and source hash.

An exception/exit 2, malformed input, changed source/DLL/PDB, second collection, aggregate,
combined selection, range selection, zero denominator, stale report, or unbound report
fails G5. Bind collector settings, raw/negative reports, all four receipts, selectors,
test result, source, DLL, and PDB hashes.

## G6 — Exact raw metadata, enum dependencies, and emitted attributes

Build the sealed packet-local C# `CarrierMetadata` tool and retain its source/project/build/
executable hashes and logs. It reads PE metadata without execution-loading the selected
owner. Extract `PageMediaSize` and `PageResolution` separately from the pinned REF, pinned
runtime, each of four standalone actors, and later each of four package actors. Retain all
twenty raw JSON outputs: identities/MVIDs, numeric flags, decoded contracts/private-field
order, tokens, raw signature/constant/custom-attribute blobs, layout, interfaces, methods,
parameters, properties, accessors, events, and MethodImpl rows.

For every candidate run `compare-public` against REF and runtime and `compare-runtime`
against runtime. Require the complete `CONTRACT.md`: exact carrier flags `0x00100101`,
direct object base, no interface/generic/layout/extra member, exact constructor/property/
getter/ToString flags/signatures/parameter names, exact private field names/types/order and
`Private` flags, and no selected custom attributes. In all eight candidates reject every
`SuppressMessageAttribute`, `NullableAttribute`, or `NullableContextAttribute` on the
types, fields, constructors, parameters, properties, getters, returns, and `ToString`.
Record genuine REF/runtime private-body differences; do not relabel decoded equality as raw
blob equality.

Run the pinned enum metadata gate and retain raw extracts for `PageMediaSizeName` and
`PageQualitativeResolution` from REF, runtime, every standalone actor, and every package
actor. Run sealed `compare-enum` against both REF and runtime for every candidate. Its
selected view must compare exactly after excluding only image-specific tokens, RVAs, and
signature encodings. Also run the state-pinned repository `EnumMetadataGate` extraction
and exact contract comparison against the four pinned REF/runtime JSON authority objects
for every candidate. All targets must preserve local TypeDefs, Int32 underlying type,
flags/attributes, declaration field order, literal names/flags/values and raw constant
blobs: 171 literals plus `value__` and six literals plus `value__`. Explain only expected
target-framework AssemblyRef versions. Reject emitted suppression attributes on
`PageMediaSizeName`. Struct layout is explicitly N/A; carrier class auto-layout/no-
ClassLayout remains mandatory.

## G7 — Four-target package and provenance closure

After G2–G6 standalone gates pass, pack `RPF.ReachFramework` in Release with
`--no-build --no-restore` from the unchanged admitted four outputs. Retain binlog, evaluated
pack inputs, stdout/stderr/exit, archive, SHA-256, nuspec, and every extracted stream.
Sort `unzip -Z1` with `LC_ALL=C` and require byte equality with
`templates/package-paths.txt`: exactly 17 paths, including one DLL/XML pair for each of
net8.0/net9.0/net10.0/net11.0 and exactly nine package-level metadata/license/readme/icon
paths. Reject PDBs, ref substitutes, duplicate owners, full upstream source/archive, or any
extra path.

Each packaged DLL must be byte-identical to its matching G2 standalone actor and pass G6
under its own package extraction name. Each XML must match the corresponding standalone
XML and contain both carrier entries. Require package README
`c758d01e...ff6c4`, repository LICENSE `2aa4882a...9d5`, icon
`28ff0476...62e7a`, WPF license `ae48df11...353b`, NOTICE
`0809f977...3a1`, the corrected nuspec description, and four dependency/lib target
groups. Package inspection, not project text, establishes inclusion.

## G8 — Result-bound documents and ordered navigation

Only after G0–G7 pass, seed a fresh phase-B staging tree from the four packet templates and
four `navigation/postimages` files. Rename the staged template to `ROOT-RESULTS.md`.
Populate every measured field solely from retained receipts. Update prior-version controller
language to v3893, the twelve phase-A paths, four focused/caller actors, positive and
negative coverage, twenty carrier extracts plus enum extracts, eight standalone/package
actors, 17 package paths, evidence manifest count/hash, exact current preimages, force-add
handling, and bounded disposition.

Replace only page-media pending wording in the four navigation files; preserve the exact
bounded-accepted QueryContinueDrag bytes already present. Do not edit
`docs/api-parity-worklist.json` or dated/generated inventories. Validate every relative
link and the `completion-and-xps-progress-payloads` anchor. Run PacketIntegrator `check-b`
and `apply-b` with one unchanged status guard. It rejects page-media pending placeholders,
nonfinal result naming, stale preimages, unrelated dirty drift, or a destination collision.

Allowed claims are limited to the exact managed metadata, stored-value behavior, reference
identity, observed culture formatting, TFMs actually executed, caller compatibility, and
inspected package contents. Do not claim printer acceptance, printer discovery/config,
PrintTicket/PrintCapabilities behavior, Print Schema processing, XPS backend behavior,
signing, spooler/driver/native behavior, genuine Windows execution, or whole-package/WPF
parity.

## G9 — Force-add, tracking, seal, and independent closure

Create `Evidence/root-v3893/MANIFEST.sha256` in deterministic relative-path order over
every evidence file except itself; independently verify it. Create a complete path ledger
for all phase-A destinations, phase-B destinations, and evidence manifest rows. Add normal
paths ordinarily. For each retained path matching `git check-ignore --no-index`, use
`git add -f`; expected ignored roles include PDB, binlog, TRX/log, NuGet archives,
`coverage*`, `.coverage`, and `.coveragexml`. Require `git ls-files --error-unmatch` for
every ledger row and require its index blob SHA-256 to equal the sealed working file.

Retain final status/diff, staged path list, maps, all receipts, final document/navigation
hashes, and a final source/binary/report binding graph. An independent reviewer must rehash
the packet and evidence manifest; verify every gate, positive/negative control, actor,
package stream, final link, tracking row, and user-dirty preservation; and issue explicit
PASS. Any stale guard, warning, skip, missing actor/asset, emitted suppression, enum drift,
untracked ignored receipt, page-media pending claim, or unbound result keeps the slice
rejected.
