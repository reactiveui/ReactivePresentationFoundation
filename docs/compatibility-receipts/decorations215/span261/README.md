# Public XAML Span and Section graph receipt

Linux x64, net10.0, 2026-10-24. This receipt covers the canonical `Span.Inlines` and `Section.Blocks` content metadata and runtime creation/collection access for Span, Bold, Italic, Underline and Section. It does not establish full WPF or PresentationFramework NativeAOT support.

`NativeContentGraphProbe.cs` is a standalone operational C# executable, not a TUnit fixture. Every invocation parses exactly one XAML case in a fresh process. Its first framework operation is `XamlReader.Parse`; it never directly constructs a framework object, references a concrete content getter or a concrete static dependency-property field, or roots framework reflection metadata. Concrete document types occur only as strings. It checks the root type and ordered logical descendants with their depth through `LogicalTreeHelper.GetChildren(DependencyObject)`. For every Run it discovers the local Text dependency property by its name and owner through `GetLocalValueEnumerator`, reads its value with `GetValue`, and checks the string logical leaf. An empty graph or wrong text therefore fails even if parsing itself returns without throwing.

The eight fresh-process cases are Span/Run, Bold/Run, Italic/Run, Underline/Run, Section/Paragraph/Run, FlowDocument/Section/Paragraph/Bold/Run, explicit Span.Inlines/Run, and explicit Section.Blocks/Paragraph/Run. Expected logical-node counts including string leaves are 3, 3, 3, 3, 4, 6, 3 and 4.

## Binary inputs and baseline

The baseline PresentationFramework SHA256 is `cfe6083e5d50aa5d5d0df3930d2c82e3523c553838fd8b14025485728345bb4e`. The nine raw DLLs were copied from the previous content257 receipt's frozen `/tmp/rpf-content257/corrected/refs` to `/tmp/rpf-span261/baseline/refs` before the corrected framework build. `baseline-inputs.sha256` records every input. This verifies a historical binary snapshot; it does not recreate its entire source tree.

Baseline JIT builds with zero warnings/errors. Six implicit-content cases fail with exit 134: the five direct containers retain only their root, and the nested FlowDocument retains just FlowDocument and Section. Both explicit-property cases pass with exact text and descendants. These failures and their actual process exit statuses are retained in `baseline-jit-execution.txt`; core dumps were disabled with `ulimit -c 0`.

The corrected PresentationFramework SHA256 is `46394114cc975dd76da47360196b93941e6f51df364a754f65f7fa028c2ced2b`. Its strict net10 Debug build has zero warnings/errors (`framework-strict-build.txt`). The nine raw DLLs were frozen into `/tmp/rpf-span261/corrected/refs` immediately after that build; all hashes are in `corrected-inputs.sha256`. Corrected JIT builds with zero warnings/errors and all eight graph cases pass with exact descendants and text.

Baseline NativeAOT publication succeeded. All eight baseline native cases fail with exit 134 because the parser cannot create the unrooted Span, Bold, Italic, Underline or Section type; the nested document fails when reaching Section. `baseline-native-execution.txt` retains every failure, including explicit-property cases.

Corrected linux-x64 NativeAOT publication succeeds and all eight graph cases pass with exit 0. Both successful native publications retain four IL2104 assembly trim warnings (WindowsBase, System.Xaml, PresentationCore and PresentationFramework) and one System.Xaml IL3053 AOT analysis warning. Those existing warnings remain unresolved; no suppression or reflection root was added.

The initial baseline native publish, using `DOTNET_PROCESSOR_COUNT=1`, failed with `BadImageFormatException: Invalid compressed integer` while reading portable-PDB sequence points. Its complete diagnostic and exit 1 are retained in `baseline-native-publish-initial-failure.txt`. After the active managed test build completed, idle .NET build servers were shut down (`build-server-shutdown.txt`) and the otherwise identical publication was retried with two CPUs; it succeeded. The precise cause of the initial failure is unestablished. Probe symbols/project settings were unchanged, and no diagnostic was suppressed.

## Reproduction

Copy the saved project and source into each temporary directory outside the repository, so repository-wide build imports do not change this standalone probe. `FrameworkDllDirectory` selects the frozen nine-DLL input set. Project dependencies are pinned to ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13. The same saved source/project are used for every comparison.

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build /tmp/rpf-span261/baseline/Probe.csproj -c Release -p:FrameworkDllDirectory=/tmp/rpf-span261/baseline/refs
DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-span261/baseline/Probe.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory=/tmp/rpf-span261/baseline/refs -o /tmp/rpf-span261/baseline/native

ulimit -c 0
for scenario in span-run bold-run italic-run underline-run section-paragraph-run fullynested-flowdocument-section-paragraph-bold-run span-explicit section-explicit; do
  DOTNET_PROCESSOR_COUNT=2 dotnet /tmp/rpf-span261/baseline/bin/Release/net10.0/Probe.dll "$scenario"
  DOTNET_PROCESSOR_COUNT=2 /tmp/rpf-span261/baseline/native/Probe "$scenario"
done
```

Corrected commands replace `baseline` with `corrected`. Execution logs preserve the command, full output and actual exit for each process. Saved source/project and native executable hashes are recorded in `probe-artifacts.sha256`; temporary binaries are not committed.

## Managed regression evidence supplied by the parent session

The six disjoint cohorts in `test-filters.json` total 2,754 passing cases, zero failed/skipped: PresentationFramework core 1,971, documents 382, isolated implicit style 19, focused content/line-height 158, Skia 158 and Media 66. The focused 158 comprise 123 prior cases and 35 new Span/Section cases. Cohort logs and strict framework/test/Skia build logs are saved alongside this receipt. Every recorded strict build has zero warnings/errors. The parent session owns these managed test executions and the durable queue handoff; this standalone probe is separate operational evidence.

## Canonical metadata and limits

The content names are pinned to WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: [Span.Inlines content attribute](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Span.cs#L16) and [Section.Blocks content attribute](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Section.cs#L15). These exact declarations were checked from pinned upstream source.

This is Linux Debug framework input with Release probe optimization targeting net10.0. Windows desktop execution, net11.0, arbitrary derived/custom content classes, broader XAML members, document layout/rendering and full native parity remain outside this evidence. No new warning suppression or reflection root was added. The parent session owns managed TUnit cohort execution and durable queue updates; this delegated task changes only this receipt directory and makes no commits. Required repository MCP servers/skill were unavailable in the tool catalog; these explicit operational executables use the existing raw-DLL probe fallback and do not substitute for a TUnit fixture.
