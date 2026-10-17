# Foundation external routes V425 — source prepared, root execution pending

2026-10-17. Sole written directory: this V425 directory. No product edits, Git,
test, runtime execution, Python, Node, archive extraction or download occurred.
The first strict root build failed on seven analyzer diagnostics, recorded at
`artifacts/foundation-routes-v425/build.log`: SYSLIB1045 for the SHA256 regex,
CA1812 for the four private JSON-deserialized manifest record types, and two
CA1851 diagnostics on the byte-identical reused V325 controls helper. Probe source
preparation now addresses those diagnostics with generated regex, type-specific
deserialization justifications, and a narrowly targeted suppression for the reused
helper. Rebuild is pending; no successful compile or execution is claimed.
This work prepares an exact 25-route probe, not Stage B acceptance or promotion.

The retained root result at `artifacts/foundation-portable-inputs-v420/portable-result.json`
has `Pass=true`, `Failures=[]`, `MigrationReceipt=false`. Its SHA256 is
`d4fa5436336588fc93df5be09182c21d6f3fcc5dc86cfd7bc3710eada1212d93`.
The ordinary C# carrier forwarded the two public outers against official portable
System.IO.Packaging 10.0.0 `lib/net10.0`, and emitted the exact four canonical rows,
including `Package+PartOperation` and `PackUriHelper+ValidatedPartUri`. Both selected
compiler/runtime inputs contain their direct internal nested TypeDefs. The desktop
proof also passed. These facts supersede the unresolved-emission guidance in V403;
see [CORRECTIONS.md](CORRECTIONS.md). No custom WPF emitter or visibility change is needed.

`Probe/` prepares a metadata-only verifier for V403's byte-identical `remaining-25.tsv`:
17 Packaging names (15 top-level, two internal nested) and eight Permissions names.
It compares raw rows against the independently pinned genuine canonical WindowsBase,
records both image-local numeric handles, checks flags, exact names/namespace,
TypeDefId, implementation kind, linked parent name and exact target identity, and
resolves all 25 through the V325 full-identity graph. Compiler/runtime graphs are
separate for every TFM. The selected destination must physically define each name;
internal children require NestedAssembly visibility and the exact declaring type.
No IsForwarder-only filter or public-only destination lookup discards the children.
The input can be the genuine canonical oracle, a future 25-row nonshipping carrier,
or a future candidate WindowsBase; SourceKind is retained so oracle resolution
cannot be confused with proof of product emission. No new carrier is needed to
answer whether the actual canonical 25 routes resolve against selected portable bytes.

`Probe/V325Graph.cs` copies exact source spans from V325, preserving the resolver,
node model, duplicate image/owner checks, digest guard, ObjectModel contract and
constants without edits. `Probe/V325Controls.cs` is the entire original negative
control file, byte-for-byte. [records/V325-REUSE.md](records/V325-REUSE.md) identifies
the spans and hashes. This is reuse of the existing graph engine, not another
ObjectModel implementation. `V425Controls.cs` adds raw child flag/parent/identity
mutations and explicit internal-definition positives/missing-child negatives.
All controls remain synthetic source; genuine mutated-PE controls are still root work.

The probe separately traverses every export and records every AssemblyRef in every
pinned external/dependency image. `Routes25Pass` requires all eight role reports
(four TFMs × compiler/runtime) and no route/input failure. `ExactDependencyClosurePass`
also requires every full identity to be present and every dependency export to
resolve. Overall `Pass` requires both; exit code is nonzero otherwise. Missing
foreign images are never silently accepted. These strict results are deliberately
separate: net11's compatible net10 package assets can have v10 framework AssemblyRefs
while the actual net11 compiler/runtime files physically have v11 identities. The
probe reports that mismatch; it never normalizes versions, supplies fake v10 refs,
or uses successful .NET binding to claim exact-identity equality. A future runtime
compatibility gate is separate evidence, not a reason to weaken the V325 resolver.

The complete portable NuGet closure, derived from actual nuspecs, is Packaging
10.0.0 + Permissions 10.0.0 + Extensions selected at the current 10.0.13. Packaging's
net8/net9/net10 groups are empty. Permissions' matching groups require Extensions
>=10.0.0. The selected Extensions 10.0.13 groups are empty. net11 maps explicitly to
the net10 group/assets. System.Memory 4.6.3 is Packaging's **netstandard2.0-only**
dependency; AccessControl 6.0.0 is Permissions' **net462/netstandard2.0-only**
dependency. Neither is a further NuGet package edge in these selected groups.
Framework AssemblyRefs (including AccessControl, Runtime, Cryptography, ObjectModel
and runtime CoreLib forwarder chains) still require actual framework metadata pins;
package-level closure alone is not complete CLR dependency evidence.

A material product integration constraint remains: RPF.System.Xaml already carries
and exclusively owns official Extensions `runtimes/win/lib` 10.0.13 bytes, including
net11 reuse of net10. Its official PackageReference is build-private with no assets.
Adding a normal public Permissions dependency can introduce a second Extensions
NuGet owner/generic implementation. The new product patch must preserve the existing
owner policy and explicitly reconcile this edge in restore, references, deps and
publish; adding broad foreign-name exceptions or changing the embedded bytes is not
an accepted shortcut. The probe pins the existing reviewed Windows implementation
as both metadata roles and does not assert cross-platform behavior of Windows APIs.

[selection-plan.json](selection-plan.json) records known hashes and all four role
mappings. Nulls are explicit root work, not executable pins. [pins.schema.json](pins.schema.json)
defines the strict root manifest: archive/nuspec/compiler/inventory hashes, genuine
canonical and observed-source identity pins, per-TFM compiler evidence, separate
complete compiler/runtime image arrays, package entry and full physical identity.
The supplemental output contract is [receipt.schema.json](receipt.schema.json),
including exact raw exports, direct definitions and separate route/dependency results.
The helper rechecks hashes before and after its walks and writes create-only reports.
Root must independently authenticate archive provenance and verify actual compiler
selection against its retained invocation; declarations/URLs and a hashed log alone
do not prove either. The tool does not execute target assemblies or inspect method IL.

The next product change remains the bounded atomic patch in [NEXT-PATCH.md](NEXT-PATCH.md).
Current Stage A 21-package evidence, unsafe PC/text additions, Int32Collection debt,
new 56-API Input baseline, Ribbon, ECMA signing, SDK Version/VersionOverride/CPM and
WindowsWpf isolation remain intact. Stage B adds canonical ownership as the 22nd
first-party package and still needs full receipts, 63 exports, caller/metadata,
package, restore, behavior and platform gates. No new parity count follows here.
