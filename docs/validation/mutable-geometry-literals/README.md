# Mutable Thickness and CornerRadius

Thickness and CornerRadius now expose WPF's ordinary mutable double properties and lowercase constructor parameter names. The same genuine Microsoft WPF-reference binary that failed on the ownership-repaired baseline passes all nine selected constructor, setter, shape, finite equality, allocation and layout probes. This feature is scoped to literal mutable values, not complete geometry or converter compatibility.

The strict candidate is based on published parent `7967acdec75a3cea10a4c9688d50054f2a4f1b07`, including canonical ownership, UIElementCollection.Add, Style setters and the Style allocation optimization. WindowsBase, PresentationCore, both facades/compatibility and PresentationFramework were rebuilt coherently from source. All executed managed consumers were rebuilt against the ordinary setters; no old managed product binaries were substituted.

| Strict gate | Passed | Failed / skipped |
| --- | ---: | ---: |
| Core | 27 | 0 / 0 |
| WindowsBase | 122 | 0 / 0 |
| Presentation | 1,159 | 0 / 0 |
| Binary compatibility | 10 | 0 / 0 |
| SDK/compiler | 289 | 0 / 0 |
| Skia | 155 | 0 / 0 |

Every successful build reports zero warnings/errors with repository analyzers intact. The five WindowsBase and two Presentation tests cover copied values, boxing, dictionary-key snapshots and actual Border dependency-property storage. The new Skia test verifies pixels after copied padding and uniform corner radii are reassigned, with explicit layout invalidation. Root independently replayed this test once, with zero failures/skips, guarding all 128 runtime files including native assets and all ten candidate source paths before and after execution.

The [shared SDK example](../../../validation/MutableGeometry/README.md) compiles unchanged with the portable SDK backend and the Microsoft WPF backend. Its actual portable SDK-built assembly was loaded through a separate fixture and its configured Border values checked successfully. This factory is API/build/execution proof, not a rendered application: its asymmetric radii currently encounter Border's uniform-radius rendering restriction, and Border's stroke rendering uses the left thickness. Asymmetric Border rendering is separate work. The uniform-radius pixel test does not establish automatic property invalidation behavior.

The unchanged genuine binary was compiled against Microsoft.WindowsDesktop.App.Ref **10.0.13 before candidate implementation**. Selected results are in [the final observations](raw/fixture-phases/genuine-additive/all-observations.json). The exact same CoreCases.cs source separately compiles against this RPF candidate and passes all six functional source-control cases; its baseline compile errors are retained. Recompilation is not substituted for the original genuine binary proof. Both initial and final independent root replay receipts are retained, including source, fixture and runtime guards.

The public-metadata decoder records **20 WPF declaration members per type**, all matching after removing assembly-owner labels and excluding only the two documented additive RPF Deconstruct methods. The normalized projection hashes both equal `f539fe88a9a13f41131589ef07302f7205befa212b457d548ccbbce47afb7823`. Raw declarations retain signatures, constructor parameter names, interfaces, method flags and field absence. This projection does not cover every custom attribute or establish runtime behavioral completeness. The reference method-attribute probe establishes that the pinned public ToString methods do not carry IsReadOnly; the implementation retains that shape. Only public/protected reference metadata and public documentation were examined, never Microsoft implementation bodies or private implementation fields.

Existing RPF Deconstruct methods are preserved with their original four uppercase out-parameter names. An unchanged precompiled RPF deconstruction caller returns the success marker 31. Old init-only setter calls from that same binary report MissingMethodException: changing their required-modifier signatures is necessary for WPF ordinary setters, so old RPF callers using init setters must be recompiled. An intermediate candidate unnecessarily removed Deconstruct; its rejected failure history is retained separately and is not the final contract. Method-local analyzer suppressions preserve the exact WPF typed-Equals parameter names and public method metadata, mutable value hashing, and the existing additive Deconstruct parameter names. The private Control padding validator now accepts Thickness by value to avoid readonly-in defensive copies; its validation logic is unchanged.

Ten selected metadata-only closure/fixture profiles pass with zero old public geometry init-setter references and zero get_UnsetValue references. Seven RPF closures also establish all eight ordinary setter definitions, both additive Deconstruct methods and the readonly DependencyProperty.UnsetValue field. Three reference-only profiles cover Core, the genuine fixture and the Windows WPF example without claiming RPF definitions there. A retained negative control detects all eight old init-setter references. The [compact profile summary](raw/final-closure-audits-summary.json) identifies each scope; these audits read declarations and MemberRefs, not method bodies.

On the executed Linux-x64 .NET 10 runtime, both structs occupy **32 managed and marshalled bytes**, contain no managed references and have sequential layout. Construction and component updates each allocate **0 bytes over 4,096 iterations**. The boxing positive control allocates 393,216 bytes for 8,192 boxes. These are RPF observations, not WPF runtime size or speed claims. The public reference's Size1 placeholder does not establish actual WPF size/private field order. No timing improvement is claimed for the private value carrier.

Known limits remain: the four genuine converter probes still report TypeLoadException; real converters and TypeDescriptor attributes are a separate functional feature. Exact WPF string formatting, culture handling, NaN equality and hash algorithms remain unverified. Current RPF equality/hash/string behavior is retained internally. Windows WPF runtime execution, native window/input execution, asymmetric Border rendering and complete geometry compatibility are not claimed.

Builds used CopyLocalRuntimeTargetAssets=false to avoid foreign-RID native bundles. After the last build, each SDK/Skia runtime received only five Linux-x64 third-party native files totaling 18,330,749 bytes from pinned NuGet payloads. SHA-256, cmp, source/destination modes and post-run hashes were verified; destinations are read-only separate files. No old RPF/native-engine binary reuse or fresh Rust/native build is claimed.

The [source manifest](source-stage/manifest.json) records exact original/proposed sources for three product files, three test files and four validation files, with a complete patch and inverse check. The original baseline manifests, failed analyzer/build attempts, pre-additive candidate receipts, immutable genuine/legacy fixtures and independent reviews remain retained. Large snapshots, test reports, XML and fixture binaries are lossless gzip/base64 text archives; [archives.json](archives.json) maps original/encoded SHA-256 and byte counts. Restore them with the existing [BCL C# helper](../../wpf-supporting-api-inventory/RestoreInventory.cs). The restored originals have been hash-verified; raw frozen local evidence remains unchanged.

Reproduction uses the archived drivers under drivers, whose absolute workspace locations describe the exact executed inputs. Build products through the repository's normal strict projects. For the isolated metadata utilities, copy the desired tools subdirectory outside the checkout and build its project normally with the .NET 11 SDK targeting .NET 10, or explicitly disable Directory.Build imports for that utility only. GeometryClosureAudit accepts a runtime directory and a new JSON output path, plus optional --references-only; the reference-only mode makes no product-definition claim. The unchanged HeaderedDecoder and DeclarationInputCapture sources accompany the utility. The public declaration inventory tool and pinned reference hashes are also recorded in the supporting inventory; current inputs and outputs are retained here.

For example, after copying tools/GeometryClosureAudit to an isolated directory, the tested build and metadata-audit command forms are:

```sh
DOTNET_GCHeapHardLimit=0x20000000 DOTNET_gcServer=0 dotnet build GeometryClosureAudit.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers
DOTNET_GCHeapHardLimit=0x08000000 DOTNET_gcServer=0 dotnet bin/Release/net10.0/GeometryClosureAudit.dll /absolute/fresh/runtime /absolute/new-profile.json
```

Restore archived proof files into a new output directory with the already published helper:

```sh
ImportDirectoryBuildProps=false ImportDirectoryBuildTargets=false dotnet run --file docs/wpf-supporting-api-inventory/RestoreInventory.cs -- docs/validation/mutable-geometry-literals /absolute/new-restored-proof
```

The raw archive originals are restored at their recorded relative paths, including the original genuine and legacy fixture binaries. Use fresh isolated runner directories as shown in the replay driver; never execute a loader that writes observations inside a frozen historical runtime.

Two raw declaration comparison files use a `.diff.txt` publication suffix; their bytes are unchanged. The [publication path map](publication-path-map.txt) records these names. Original drivers and frozen manifests retain the executed filenames.
