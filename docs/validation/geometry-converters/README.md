# Geometry string converters

This feature adds functional `System.Windows.ThicknessConverter` and `System.Windows.CornerRadiusConverter` classes in their canonical `PresentationFramework` assembly. Geometry values remain in the dependency-property engine. Their qualified string `TypeConverter` attributes avoid a reverse project reference, and `TypeDescriptor.GetConverter` returns the real framework converter rather than a fallback.

The documented string forms covered here are one, two, or four thickness components and one or four corner-radius components. A two-component thickness supplies left/right and top/bottom respectively. Thickness components accept the documented `px`, `in`, `cm`, and `pt` units, with 96 device-independent pixels per inch. Conversion honors the supplied numeric culture, and finite invariant values round-trip through strings. The parser reads spans into a four-element stack buffer rather than splitting or allocating component strings.

For example, `new ThicknessConverter().ConvertFromInvariantString("6px,3pt")` returns thickness with left/right 6 and top/bottom 4. `new CornerRadiusConverter().ConvertFromInvariantString("8")` returns four radii of 8. The shared SDK example below exercises these forms, mutable padding reassignment, formatting, and `TypeDescriptor` discovery.

Each converter has the five public declarations captured from pinned WPF 10.0.13 reference metadata: its constructor and the four `TypeConverter` overrides. Public parameter names support unchanged named-argument callers. Method-local naming suppressions retain these WPF names where they differ from BCL base parameter names; product analyzers remain enabled. The pinned geometry attributes use the `Type` attribute constructor. RPF uses qualified strings to preserve the assembly dependency graph, so the attribute constructor representation and exact `ConverterTypeName` text are not asserted identical.

The unchanged genuine-reference fixture was compiled before either converter was implemented. Its original converter-absent failures remain frozen. With actual converters present but the original host, direct construction worked while three discovery checks resolved a converter from the Default load context for geometry from an isolated context. A single `EnterContextualReflection()` using declaration now spans the host's load, lookup, validation, and invocation. The same fixture passes all seven functional checks; its three separate observational entry points also produce their reports. Both observed converter identities and converted value types now match the isolated geometry context.

A bounded restoration probe verifies success, missing lookup, unsupported signature, and throwing entry points with an initially empty ambient context, an existing Default context, and a nested named context. All twelve cases restore the exact previous context object, and nested scope exit restores contexts in order. This does not establish asynchronous completion, unload, or broader loader guarantees. The original application exception unwrapping remains unchanged.

The same SDK example source builds against the portable and Windows WPF backends with zero warnings or errors. Both compiled binaries execute successfully on the candidate runtime with marker 31 and unchanged source/runtime guards. The Windows build resolves the pinned 10.0.13 reference package. The example uses named converter arguments, thickness units, mutable padding reassignment, round-trip formatting, and real converter discovery. These are API/build and portable-runtime results; they establish no visual or native WPF execution result.

An 8,192-iteration RPF allocation observation records 393,216 bytes for each tested parse case, exactly the manual boxing controls: 48 bytes per required boxed geometry result. Cases cover two/four thickness components, four supported-unit components, and one/four corner-radius components. Formatting values boxed before the interval records 327,680 bytes, or 40 bytes per resulting string. Actual results and types are checked separately. These are bounded RPF observations without a native WPF timing or allocation comparison.

Root independently replayed the unchanged fixture and restoration probe. All seven functional and three observational markers passed; both detailed discovery records had exact converter and value identities outside Default. All twelve restoration cases, nested order, and final restoration passed. Seven source guards, sixteen original positive runtime files, eight restoration runtime files, and twenty-four copied runtime files remained unchanged before and after execution.

The compiled declaration audit matches both canonical converter owners and all five declaration rows per converter, with zero missing or extra exact rows. It retains base types, interfaces, virtualness, complete signatures, and parameter names; it does not audit all custom attributes or behavior. The narrow converter suite passed 1,263 tests with zero skips against the published Binding and Style prerequisites. A separate closure also includes the independently frozen Logical feature and passed 1,306 framework tests with zero skips. These are distinct source and runtime scopes; the Logical additions are not part of this converter feature's product delta.

The unchanged converter fixture and restoration utility were replayed again on a copy of the fresh combined closure. All seven functional and three observational markers passed, both converter/value identities matched the isolated context, and all twelve ambient restoration cases plus nested order and final restoration passed. The thirty-three original runtime files and nineteen copied execution inputs remained unchanged. This replay uses fresh combined managed products rather than reusing the earlier narrow converter products.

The same composed source closure also passed WindowsBase 122/122, compatibility 10/10, SDK 289/289, and Skia 159/159, all with zero skips. The relevant product and consumer builds completed with zero warnings or errors. Source, runtime, and two external native-input guards passed. The first SDK run passed 288 and failed one because its temporary projects lived under the repository and inherited repository package imports. Its failure remains recorded; rerunning the unchanged suite with a temporary directory outside the repository and shared compilation disabled for its implicit fixture builds passed all 289 in 36.486 seconds. Skia passed all 159 in 3.078 seconds. Root independently reviewed the four actual TRX counters and rechecked all four complete runtime inventories plus the 1,290-source inventory; this was an evidence review, without an additional execution of those four suites. These shared gates include Logical and retain that separately frozen source scope; they do not expand the converter-only product delta or establish native WPF behavior.

Unknown native WPF numeric-object acceptance, custom list-separator policy, NaN/infinity handling, error families/order, and string normalization remain observational. The selected finite documented string cases, declaration shape, canonical physical owner, real discovery, and bounded host restoration are the claims made here. There is no complete converter or runtime parity claim, and no Microsoft implementation body was read or executed.

The narrow compiled product inputs match published parent `fc273d7e5e1d94400330fd42c46f5aa2edd2cd0f` except the six converter/attribute/host product files. Binding and Style are prerequisites, and the Menu publication contributes no product-source changes to this comparison. The shared final Logical gate adds its own independently frozen feature; its source/runtime scope must be recorded separately.

Selected evidence is directly readable:

| Evidence | Receipt |
| --- | --- |
| Pinned reference and compiled candidate declaration rows | Reference, candidate, comparison |
| Pinned attribute constructor representation | Public metadata |
| Actual wrong-context and corrected genuine calls | Before, after, exact identities |
| Bounded synchronous context restoration | Twelve cases and nested order |
| Allocation control and actual outcomes | Guarded measurement |
| Unchanged SDK example binaries executed on RPF | Portable, Windows-reference |
| Independent root replay | Scope and result, exact driver |
| Fresh combined converter replay | All ten markers, exact identities, ambient restoration, unchanged driver |
| Independent root replay on the final combined closure | Scope and result, extra source/runtime guards |
| Separate composed 1,306-test framework result | Root scope and result, stdout, frozen source manifest |
| Shared WindowsBase and compatibility gates | 122/122, 10/10 |
| Shared SDK original environment failure and unchanged retry | 288/289 original, 289/289 outside-repository temporary directory, retry command |
| Shared Skia gate and guarded native inputs | 159/159, native hashes, runtime guard |
| Independent review of the four remaining shared gates | Scope, counters, and full closure checks |

The archive index records original and encoded byte counts and SHA256 values for 155 lossless gzip/base64 archives. All 69,046,754 original bytes were restored and hash/length-verified with the unchanged C# helper, then independently byte-compared with their frozen source inputs. Both directory arguments retained trailing separators; the final verification records the initial 135-archive check and the additional 20-archive gate check. Readable small receipts retain their original bytes; the publication path map records data-file suffix changes. Historical 21/72-file preparation and baseline snapshots remain historical inputs; the later attribute-constructor clarification takes precedence over any earlier inference from serialized attribute text.

Three small XML evidence files are published with an added `.txt` suffix; their original bytes are unchanged. The path map records each original and published name. Historical manifests, runtime inventories, hashes, and public-document URLs retain the original XML names because they describe the frozen inputs rather than publication filenames.

To restore large data and compiled fixture bytes, run the standalone BCL helper with a new output directory. `ImportDirectoryBuildProps` and `ImportDirectoryBuildTargets` are disabled only for this isolated evidence utility, leaving product analyzers unchanged:

```sh
ImportDirectoryBuildProps=false ImportDirectoryBuildTargets=false dotnet run --file docs/validation/geometry-converters/RestoreInventory.cs -- docs/validation/geometry-converters /tmp/rpf-converter-restored
```

The helper restores archived originals under the indexed paths. Small readable receipts remain in this documentation folder; copy its `raw/` contents into the restored `raw/` tree when reconstructing a complete recorded runtime, then use the publication path map to rename normalized small text files back to their original names, including `.xml.txt` back to `.xml`, before checking the recorded inventories. Executions use `dotnet <assembly>.dll`; restoring file bytes does not establish original executable permission bits. Existing paths are deliberately rejected by the helper. The recorded drivers retain their actual original absolute workspace paths rather than silently rewriting historical commands.

The ordinary shared SDK caller is [KnownSignatureGaps.cs](../../../validation/GeometryConverters/Shared/KnownSignatureGaps.cs). Build its [source SDK project](../../../validation/GeometryConverters/SourceSdk/GeometryConverters.SourceSdk.csproj) from the repository root with `-p:RPFBackend=Portable` or `-p:RPFBackend=WindowsWpf`, `-p:RPFRuntimeTargetFrameworks=net10.0`, `-p:CopyLocalRuntimeTargetAssets=false`, `-m:1`, and `-p:UseSharedCompilation=false`. Build the source XAML compiler first for the portable backend. The separately preserved genuine caller sources are in [OriginalWpf](../../../validation/GeometryConverters/OriginalWpf); compile that isolated reference fixture without repository build imports as recorded in its original baseline. Recompiling a caller is separate evidence from executing the unchanged frozen binary.
