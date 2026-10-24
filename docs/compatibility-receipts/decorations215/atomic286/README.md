# Atomic existing-inline split receipt

Linux x64, .NET 10, 2026-10-24. `AtomicSplit.cs` is an isolated operational executable using the public `TextPointer.InsertParagraphBreak` API and a `Run` subclass overriding `OnParentChanged`. Hooks are armed after graph construction. This receipt supplements the parent's managed TUnit tests.

## Managed validation

Strict net10.0 builds of PresentationFramework, presentation tests, RPF.Wpf.Skia, Skia tests and media tests pass with zero warnings/errors, using `--no-restore -p:BuildProjectReferences=false -m:1 -nr:false` and home-filesystem TMPDIR. The initial test analyzer failure and final successful build logs are retained; ordinary issues were fixed without suppression. SDK/project migration settings and public APIs are unchanged.

All 2,905 distinct selected TUnit cases pass with zero failures/skips: presentation core 1,971, documents 382, isolated style 19, focused additions 309 (including six new atomic-split cases), Skia 158 and media 66. `managed-test-filters.json` records the exact project/filter pairs. Execute `dotnet tests/<project>/bin/Debug/net10.0/<project>.dll --treenode-filter <filter> --progress off --no-ansi --results-directory <scratch>`. Per-cohort logs retain actual counts.

The new six cases also pass in a separate run, with related pointer 27, insertion 94 and Hyperlink 16 cases passing. These runs overlap the broader cohorts and are not added to its distinct total. Against isolated frozen pre-fix dependencies, the identical test DLL fails all six new cases (exit 2); `tests-atomic-baseline.txt` retains those expected failures. Test DLL SHA256 is `55e853b01015ef8a9492396c0893a438da71d0d0cc85edbd8e3f7e4969e4bc8d`; the source and corrected test-runtime framework hashes match the native-proven `f58ea58c217b232eb986d02cb10350710f6eb9a0244ce89cf0b3e581207264fb`.

## Split behavior

The four cases exercise direct paragraph splitting, nested Bold/Span/paragraph splitting, and a throwing-callback variant of each. Existing moved children retain their identities. During each moved-Run callback, the executable checks connected logical parents and child lists and reads a live text anchor. Reading inside the callback makes the old remove/add detachment observable: a subsequently reattached child does not hide the anchor collapse. Before the first child callback of a split, all of that split's moved siblings and the populated destination shell must be committed and attached. Inherited formatting is checked during the successful direct and nested callbacks; later anchor insertion must edit the same Run.

The nested operation consists of successive split primitives. An inner callback can occur before the subsequent outer span and paragraph split. A failure from the inner split stops those subsequent splits while retaining the completed, connected inner split; this is explicitly checked. No operation-wide rollback or complete outer topology before the first inner callback is claimed.

In both failure cases the first and later moved-child callbacks throw distinct exceptions, followed by a throwing document Changed callback. The executable requires all three callbacks to be attempted, preserves the first exception's object identity, checks the committed current split, then disables the throw hooks and performs a live-anchor edit. A second Changed notification confirms the change scopes were balanced.

## Results

The unchanged source/project builds against both frozen inputs with zero warnings/errors, exit 0. The baseline JIT process passes 0/4 cases and exits 1: the successful-edit cases expose detached shells, collapsed callback-read anchors and incomplete moved sibling graphs; the failure cases do not retain the first exception when later callbacks throw. The corrected JIT process passes 4/4 cases, exit 0.

The same corrected source/project publishes with linux-x64 NativeAOT, exit 0, and its native executable passes 4/4 cases, exit 0. Publication retains four IL2104 assembly trim warnings (WindowsBase, PresentationFramework, PresentationCore and System.Xaml) and one IL3053 AOT analysis warning (System.Xaml). This is operational success for these cases with known analysis warnings, not warning-free AOT certification. No baseline native publication was needed for the discriminating same-source JIT negative control.

`baseline-jit-*` and `corrected-jit-*` retain build/execution outputs and actual statuses; `corrected-native-*` retain publication/execution outputs. The strict product build in `source-build.txt` has zero warnings/errors. Corrected PresentationFramework SHA256 is `f58ea58c217b232eb986d02cb10350710f6eb9a0244ce89cf0b3e581207264fb`; the source output still matched the frozen native input after execution and before the compiler slot passed to managed test compilation.

## Reproduction and inputs

`AtomicSplit.csproj` pins ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13. Sources/projects are copied outside the repository to `/home/engineer/.cache/rpf-atomic286/<variant>/probe`, so repository build imports do not apply. A raw wildcard reference selects the nine frozen framework DLLs in `<variant>/refs`. `reproduction-commands.txt` records orchestration, process exits and the two-CPU/home-filesystem TMPDIR native configuration. Only the input DLL directory differs between the final baseline and corrected consumers.

`baseline-inputs.sha256` records the nine DLLs copied before source compilation. Baseline PresentationFramework SHA256 is `b33f61d4a2f346bab433918c39272691951bb061c8937879308f11022a648383`. This is the previous published Hyperlink receipt's binary snapshot, not a reconstruction of its complete source tree. `corrected-inputs.sha256` records the final nine-DLL input set. `source-project-identities.sha256` records the identical probe sources/projects in this receipt and both scratch consumers; `probe-artifacts.sha256` records operational output binaries. `source-freeze.json` records product source identities and the frozen PresentationFramework hash.

## Compatibility limits

`canonical-sources.txt` pins WPF source to `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, including `TextPointer.InsertParagraphBreak` and its `TextRangeEdit` split route. WPF wraps the edit in BeginChange/EndChange and splits formatting ancestors and the paragraph. No Windows WPF runtime execution was performed here. The subclass callback order, first-error preservation and connected-topology checks are RPF consistency guarantees, not a measured WPF callback sequence.

The direct consumer intentionally roots the public document APIs and custom Run subclass that it uses. No reflection roots, descriptors, DynamicDependency annotations or trim/AOT warning suppressions are added. These four operational cases do not establish arbitrary XAML, range-constructor wrapping, rendering/layout compatibility, arbitrary custom document types or full WPF/PresentationFramework NativeAOT support. Actual publication warnings remain in the logs.

The required reactive-memory skill/server, Mtpunittest server and reactive multi-agent MCP server were unavailable in the discovered session inventory. Work was delegated through the available collaboration tools under the parent's existing `textblock-inline-formatting` claim. The parent owns managed test evidence, queue updates and commits; this delegated task changes only this receipt directory.
