# Packaging nested forwarder V406 — source proof and bounded desktop fixture

2026-10-17. The source-only phase made no C# compilation, helper/target execution, archive
extraction, private IL inspection, decompilation, Git, Python or Node calls. Later root
strict rebuilds and desktop plus portable-input metadata-reader probes are recorded in
`docs/validation/packaging-nested-forwarder-probe-2026-10-17/README.md`; retained logs and
JSON are under `artifacts/packaging-forward-probe-v406/` and
`docs/validation/packaging-nested-forwarder-probe-2026-10-17/evidence-v420/`. No
product/build/tools/native/assets file was changed. This is not a migration receipt.

The first root strict build attempt failed before probe execution: the reader reported CA5350
for SHA-1 used in ECMA-335 public-key-token derivation, and the carrier reported CA1016 for
missing assembly version metadata. The reader now has a narrowly scoped CA5350 justification
at the required token hash, and the nonshipping carrier declares AssemblyVersion 1.0.0.0.
The original failure logs remain unchanged. Root added the explicit AssemblyVersion attribute
to `Carrier/Forwarders.cs` because `GenerateAssemblyInfo=false` means the project property
alone does not emit that metadata. Both strict rebuilds then succeeded with zero warnings
and errors. The desktop fixture reader exited 0 with `Pass=true`, `Failures=[]`, and
`MigrationReceipt=false`.

**Yes: this exact Roslyn source automatically forwards internal nested types when a public
outer is forwarded, provided those nested TypeDefs exist in the actual compiler reference.**
The two inaccessible `typeof` expressions are unnecessary. Reference assemblies that omit
the children cannot produce their rows through this mechanism. A public outer forward alone
is therefore sufficient source syntax, but not sufficient evidence of selected-input contents.

The source is the public MIT implementation at full dotnet/dotnet commit
`820230c386db5b0106c5430b3e5aee92a7826bf5`, under `src/roslyn`; root specified installed
compiler version `5.12.0-1.26504.105`. All downloaded source files are retained unmodified,
with full original upstream paths in `source/PROVENANCE.tsv`, SHA-256 in `source/SHA256.txt`,
and MIT `source/License.txt`. We did not infer implementation from Microsoft's binary IL.
The local compiler files have separate SHA-256 observations; correspondence of those binary
bytes to the supplied compiler version/commit remains root's compiler provenance gate.
The actual root fixture used the retained genuine desktop implementation bytes
`artifacts/resource-reference-exception/oracle/System.IO.Packaging.dll` as the compiler
reference, and the same bytes as the runtime metadata input. This is explicitly a compiler
reference/runtime metadata fixture, not a portable reference asset or runtime selection.

## Exact source chain

1. `source/PENamedTypeSymbol.cs:899` maps raw `TypeAttributes.NestedAssembly` to
   `Accessibility.Internal`. `GetTypeMembers` at line 1998 calls `EnsureNestedTypesAreLoaded`;
   line 2025 enumerates `CreateNestedTypes`. Lines 2382–2475 enumerate the actual nested
   TypeDef handles, create nested symbols, and yield them. The explicit comment at line 2408
   explains that **all types, even private ones, must be imported** for language semantics.
   There is no public-only import filter here. Extension-group handling is unrelated to
   these two ordinary packaging children.
2. `source/PEModuleBuilder.cs:789` handles decoded assembly forwarder attributes. Lines
   805–807 sort top-level originals deterministically. Lines 823–832 start a depth-first
   walk at each forwarded outer. Lines 845–852 exclude only `Accessibility.Private`;
   `Internal` is not excluded. Line 857 adds the forwarder with its parent index; line 859
   obtains its nested members, and lines 927–938 push those children with that parent index.
   Thus an internal child present in the compiler input becomes an exported child without
   appearing in source `typeof` syntax. No visibility mutation or friend assembly is needed.
3. `source/MetadataWriter.cs:2228` writes these rows. Line 2260 emits the top-level attributes
   `NotPublic | TypeForwarder` (0x00200000). Lines 2270–2272 emit an empty child namespace,
   an `ExportedType` parent handle, and `NotPublic` (raw zero) for a nested forwarder.
   Line 2284 emits TypeDefId zero. The metadata writer deliberately does not copy the
   owner's NestedAssembly visibility to the exported child row. This is the canonical
   zero flag emission, not normalization introduced by our probe.

The public full-commit sources can be reconstructed by appending each provenance path to
`https://raw.githubusercontent.com/dotnet/dotnet/820230c386db5b0106c5430b3e5aee92a7826bf5/`.

## Canonical comparison and fixture limits

V178's retained `canonical-exports.tsv` gives Package at row 10, PartOperation child at row
11 (parent 10), PackUriHelper at row 19, ValidatedPartUri child at row 20 (parent 19).
The two outer flags are 2097152; the child flags are 0 and IsForwarder=false. Both chains
end at System.IO.Packaging, Version=10.0.0.0, Culture=neutral,
PublicKeyToken=b03f5f7f11d50a3a. `records/canonical-four-targets.tsv` preserves that subset.
The probe reads the genuine canonical PE again rather than treating a generated expected
fixture as its oracle. Row numbers are retained verbatim; parent relationships are compared
by the exact linked parent names because the bounded carrier has four rows rather than 63.
Flags, namespace, name, Implementation kind, TypeDefId and final identity are compared exactly.

The selected current desktop reference archive layouts are in
`records/local-archive-layout.txt`: 8.0.32, 9.0.21, 10.0.13 and 11.0.0-rc.2.26504.105 have
Packaging/Permissions under `ref/`, with no `lib/` or `runtimes/` entries. No standalone
Packaging or Permissions NuGet archive was found in the bounded inspected local roots;
see `records/LOCAL-ASSET-OBSERVATION.txt`. This does not assert that such NuGet packages
are unavailable remotely. No new binary package was downloaded or extracted by this worker.

V178 already establishes that the canonical Packaging reference omits both nested TypeDefs,
while separate genuine desktop implementation copies have both as NestedAssembly. Their
current hashes and canonical/reference/compiler hashes are recorded in
`records/LOCAL-INPUT-SHA256.txt`; the implementation copy's original runtime archive was
not located. Root must independently choose and pin genuine official portable package
archives, compile/ref/runtime entries and dependency closure before shipping claims.
Using a genuine implementation as a compiler reference is a legitimate bounded mechanism
probe, but its success does not select that desktop implementation for portable distribution.

## Prepared validation source

`Carrier/Carrier.csproj` emits only `RPF.Validation.PackagingForwardProbe`, with two outer
attributes in `Forwarders.cs`. Its only explicit BCL reference is root-selected
`PackagingInput`. `Reader/Program.cs` reads PE metadata without loading target assemblies;
it emits every export, raw parent/implementation handles, raw AssemblyRefs, owner flags,
selected nested TypeDefs, MVIDs and file hashes. It compares the bounded four canonical
rows, requires the compiler and runtime input to physically define all four with the
expected visibility, and verifies exact physical owner identity. Missing reference children
produce a failed diagnostic report, not an invented pass. An optional Permissions input
reports the eight historical names for dependency observation only; it does not certify the
other 21 historical rows or any runtime behavior.

No handcrafted metadata fallback exists. The reader writes only its JSON report to stdout.
The carrier does not use nested typeof, source-defined owners, visibility rewriting,
InternalsVisibleTo or a post-build PE editor. Both projects isolate validation settings from
product Directory.Build imports; that does not change any product compiler/analyzer setting.
The root rebuilds and metadata-reader invocation are recorded in the dated evidence record.
The reader opened PE files and inspected metadata; it did not execute or load the genuine
Packaging implementation DLL. Reader PASS establishes only the four bounded canonical
forwarder rows against the compiler-reference and runtime-metadata inputs.

V403's wording that ordinary C# accessible forwards cover only top-level surface is too
strong as a compiler capability statement: the source proves recursive nonprivate child
emission. V403's practical **HOLD remains valid** until actual selected references contain
the children and root records emitted metadata/runtime definitions. V325's strict external
identity and receipt integration remains separately required. This source result removes
an assumed need for custom deterministic metadata emission when suitable genuine compiler
inputs are selected; the desktop fixture confirms that mechanism for only these four
canonical rows. It does not prove portable closure, all 25 routes, or atomic Stage B
migration. The childless reference-only negative is documented below. V325 receipt
integration and full Stage B acceptance remain separate.

## Later root portable-input probe

Root selected official `System.IO.Packaging` 10.0.0 and `System.Security.Permissions`
10.0.0 packages, using their `lib/net10.0` assets. Packaging was both compiler reference and
runtime metadata input; the reader remains PE-only. The portable result passed with exactly
four exports and no failures. The Packaging input hash is
`9bb8a5a10d002364469cfdf98487504549aef7510646c1e4c3afc9f2d786f9f6`; the selected
Permissions asset hash is `ed5da0f65bf1f2440e74abb1ee74f515fe566cd88673e51e2c8458cb3616edc8`.
Package archive hashes, nuspecs, selected asset hashes, raw JSON and logs are preserved in
the docs evidence archive. This shows the four-row probe using these selected net10.0
portable inputs only; it does not establish all target frameworks or shipping dependency
closure.

The root childless reference-only negative used canonical WindowsDesktop 10.0.13
`ref/net10.0/System.IO.Packaging.dll` as compiler input. Its result exited 1 with `Pass=false`,
two actual outer rows, and the expected missing `Package+PartOperation` and
`PackUriHelper+ValidatedPartUri` rows (plus the exact-four-count failure). This negative is
preserved intact. NuGet signature verification exited 0 but emitted NU3018/NU3028 warnings
because certificate revocation status was unknown and the CRL server was unreachable; no
fully trusted-chain conclusion is drawn. Stage B receipt remains absent and false; the
separate all-25-row probe remains Preparing.
