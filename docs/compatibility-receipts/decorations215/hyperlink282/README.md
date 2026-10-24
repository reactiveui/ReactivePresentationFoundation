# Hyperlink insertion and public XAML compatibility receipt

## Managed validation

Strict net10.0 builds of PresentationFramework, RPF.Presentation.Tests, RPF.Wpf.Skia, RPF.Wpf.Skia.Tests and RPF.Media.Tests pass with zero warnings/errors. Builds use `--no-restore -p:BuildProjectReferences=false -m:1 -nr:false` and a home-filesystem TMPDIR; no dependency rebuild changed the native-proven framework DLL. Initial test analyzer failures and the final successful logs are retained. Ordinary analyzer issues were fixed without suppression.

All 2,899 distinct selected TUnit cases pass, zero failed/skipped: presentation core 1,971, document 382, isolated style 19, focused additions 303 (including all 41 new Hyperlink cases), Skia 158 and media 66. `managed-test-filters.json` records each exact MTP filter and project. Run the built `tests/<project>/bin/Debug/net10.0/<project>.dll` using `dotnet`, `--treenode-filter <filter> --progress off --no-ansi --results-directory <scratch>`. Cohort output files retain counts and statuses. The separate 41-case and related 119-case runs also pass; these overlap the broader cohorts and are not added to the distinct total.

The insertion constructor is moved from `schema/document-api.cs.template` into the handwritten Hyperlink partial to share Span's transaction and insertion-before-child behavior. The generated RequestNavigate event remains in the template. SDK/project migration settings are unchanged. Range constructors, owned-child reparenting, AnchoredBlock restrictions and complete WPF compatibility remain outside this section.

Linux x64, net10.0, 2026-10-24. This receipt checks the existing `Hyperlink(Inline, TextPointer)` signature's WPF-compatible null contract and insertion ordering, nested-Hyperlink rejection, and the trimmed public-XAML Hyperlink factory/content route. The frozen baseline already has a generated two-argument constructor; it rejects a null insertion position and initializes the child before insertion. This is a behavioral and annotation correction, not evidence of a previously missing signature. There is no `Hyperlink(TextPointer)` overload in the pinned WPF reference. Two-pointer range wrapping is outside this change.

## Separate operational proofs

`ParseOnly.cs` is a standalone C# executable whose first framework operation parses `<Hyperlink><Run>root</Run></Hyperlink>`. It then parses a nested FlowDocument/Paragraph/Span with two sibling Hyperlinks and a Run between them, followed by explicit `Hyperlink.Inlines` markup. The executable has no concrete document constructor, document `typeof`, concrete document content getter or static document dependency-property reference. It checks exact logical graphs through `LogicalTreeHelper` and discovers each parsed Run's text dependency property from `GetLocalValueEnumerator`.

Only after parsing, it resolves Hyperlink by its XAML namespace/name and checks the Inlines content member: public read, read-only, collection type, Content serialization, actual parsed children and getter identity. The JIT path legitimately exposes the reflected inherited declaring owner `Span`; the native known-member path exposes `Hyperlink`, matching WPF's generated known-member owner. Stable wrapper identity is an RPF consistency check, not a WPF wrapper-identity claim.

The final unchanged parse-only source/project passes all three graphs and four Hyperlink getter checks in both JIT and linux-x64 NativeAOT processes, exit 0. The initial harness required the Hyperlink declaring owner in both modes; its JIT graph parsed successfully before that overly strict assertion failed. `initial-owner-*` preserves the superseded source and evidence. Correcting the harness accepted the legitimate inherited owner; no product change was made for that failure.

`DirectApi.cs` is a separate direct-constructor executable. Its eleven cases pass in both JIT and NativeAOT, exit 0:

- Detached empty/populated content with null positions, plus inserted null content.
- Interior Run split with formatting, sibling identity, logical ownership and live left/right anchors; editing the migrated right anchor changes the split tail.
- Four distinct Span boundaries: ContentStart/ContentEnd insert inside; ElementStart/ElementEnd insert beside the Span.
- One document callback sees the inserted wrapper with its child already initialized.
- Inserting a Hyperlink inside an existing Hyperlink rejects before splitting text, adopting the payload, moving the anchor or publishing a change.
- Illegal direct or Span-wrapped Hyperlink payloads fail after the new wrapper is inserted: the empty wrapper and split Runs remain, the child remains detached, and one change is published.

Direct construction intentionally roots concrete APIs. Its success is not presented as reflection-free XAML parsing evidence; only the separate parse-only graph tests the public parser without those consumer roots. These operational executables supplement the parent's managed TUnit fixtures.

## Same-source baseline controls

The same final parse-only source/project compiles without warnings and passes all three graphs/four getter checks under baseline JIT, exit 0. Its baseline NativeAOT publication succeeds, exit 0, but the executable aborts at the first root parse with `XamlParseException: Cannot create unknown type ... Hyperlink`, exit 134. No direct-constructor executable or earlier parse has warmed or rooted that parse-only process.

The same final direct-API source/project compiles against baseline with two CS8604 warnings and zero errors, exit 0. Both baseline JIT and NativeAOT processes pass seven of eleven cases and exit 1. The detached/null-position case throws ArgumentNullException for insertionPosition, and the three illegal nested-Hyperlink cases fail because the baseline accepts them. Attached null child content, ordinary insertion/splitting, all four Span boundaries and the initialized callback pass. The new behavior is therefore not inferred from a compile failure or from every baseline operation failing.

Both baseline native publications retain four IL2104 and one IL3053 assembly warnings; the direct publication also retains the two C# nullable warnings. The baseline/corrected consumers use identical final source/project files, with only `FrameworkDllDirectory` selecting frozen input binaries. Full actual outputs and exits are in the `baseline-*` and `corrected-*` logs.

## WPF source and annotations

The canonical WPF source is pinned to `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. `canonical-sources.txt` contains source excerpts obtained with `GIT_NO_LAZY_FETCH=1 git show` because the local WPF checkout is sparse. The actual .NET 10 reference is `/home/engineer/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll`, SHA256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`.

`ReferenceAnnotationAudit.cs` reads PE metadata. The WPF child/insertion parameters have no nullable context/parameter attributes. In corrected RPF, both child-taking constructors override the enclosing context with NullableContext(0), and their parameters have no nullable attributes: their effective contract is likewise nullable-oblivious. The raw audit outputs are retained; CLR type signature blobs are not interpreted as nullable flags.

`NullableConsumer.cs` enables nullable analysis, contains no null-forgiving operators, and compiles with warnings as errors. Named `childInline`/`insertionPosition` arguments distinguish WPF's insertion overload from its two-pointer range overload. `Private=false` references make this a compile-only check.

The unchanged consumer compiles against both WPF and corrected RPF with zero warnings/errors and exit 0 (`consumer-wpf.txt`, `consumer-corrected.txt`). The frozen baseline reports three CS8625 literal-null and two CS8604 nullable-argument errors, zero warnings and exit 1 (`consumer-baseline.txt`). There are no missing-API diagnostics: the baseline already contains the insertion signature.

## Frozen inputs and limits

All scratch files and TMPDIR use `/home/engineer/.cache/rpf-hyperlink282`; `/tmp/rpf-hyperlink282` is a symlink to that directory. The nine baseline framework DLLs were copied before source compilation from the previous receipt's frozen refs. Baseline PresentationFramework SHA256 is `158e94c29c98c48d84b5ce42813eb52df0de65d93f5262e0c3f79b16e6d84563`. This is a verified historical binary snapshot, not a reconstruction of its complete source tree.

The final strict product build has zero warnings/errors. The final nine-DLL input set is recorded in `corrected-inputs.sha256`; PresentationFramework SHA256 is `b33f61d4a2f346bab433918c39272691951bb061c8937879308f11022a648383`. `source-freeze.json` identifies the product source/template snapshot. `source-project-identities.sha256` records the same final consumer sources/projects across baseline/corrected and WPF copies; `probe-artifacts.sha256` records the final operational outputs.

Both corrected native publications succeed while each emits four IL2104 assembly trim warnings (WindowsBase, PresentationFramework, PresentationCore and System.Xaml) and one IL3053 AOT analysis warning (System.Xaml). Actual warnings and process statuses are retained in the publication/execution logs. No reflection roots, linker descriptors, DynamicDependency attributes or trim/AOT warning suppressions were added to the consumers. These narrow graphs do not establish arbitrary XAML, arbitrary custom types, all WPF schema restrictions, rendering/layout parity, native CLR metadata availability or full WPF/PresentationFramework NativeAOT support.

The standalone projects pin ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13. Copy sources/projects outside the repository to avoid repository build imports, and select a frozen input directory with `FrameworkDllDirectory`. `reproduction-commands.txt` records command orchestration. Native publication/execution uses two CPUs and a home-filesystem TMPDIR; idle build servers are shut down only while holding the compiler slot. Both corrected final native executables completed successfully before that slot was released for managed test compilation.

The required reactive-memory, Mtpunittest and reactive multi-agent MCP servers/skill were absent from the available tool/skill inventory. The parent owns managed test evidence, durable queue updates and commits. This delegated work changes only this receipt directory under the parent's claim.
