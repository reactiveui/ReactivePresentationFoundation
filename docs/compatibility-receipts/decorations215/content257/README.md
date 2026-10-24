# Public XAML document content graph receipt

Linux x64, net10.0, 2026-10-24. This receipt covers exact framework content metadata and trimmed runtime collection access for `Run.Text`, `TextBlock.Inlines`, `Paragraph.Inlines`, and `FlowDocument.Blocks`. It does not establish full WPF or PresentationFramework NativeAOT support.

`NativeContentGraphProbe.cs` is a standalone C# operational executable, not a test-framework fixture. Each invocation parses one case in a fresh process before any direct framework object construction. It names concrete content types only in strings and never calls their CLR getters or references their static dependency-property fields. It checks root FullName, ordered logical descendants and their depth through `LogicalTreeHelper.GetChildren(DependencyObject)`. For every Run, it discovers the local Text dependency property by name and owner through `GetLocalValueEnumerator`, reads it through `GetValue`, and verifies its string logical child. Exceptions remain unhandled and exit nonzero.

The six cases are Run plain text, TextBlock with Run, TextBlock with mixed plain text and Run, explicit TextBlock.Inlines, Paragraph with Run, and FlowDocument with Paragraph and Run. Node counts, including string logical leaves, are 2, 3, 7, 3, 3, and 4.

## Executed comparison

Corrected PresentationFramework SHA256 is `cfe6083e5d50aa5d5d0df3930d2c82e3523c553838fd8b14025485728345bb4e`. Raw Debug framework DLL inputs were frozen into `/tmp/rpf-content257/corrected/refs` after the final strict framework build. JIT build succeeded with zero warnings/errors. All six JIT and all six linux-x64 NativeAOT invocations passed. Native publish retained four IL2104 assembly trim warnings and one System.Xaml IL3053 AOT analysis warning; no warning suppression or reflection roots were added.

The historical baseline PresentationFramework SHA256 is `fa7963f32eaa9b8ffea2f6b2b5776388adfdc167234808822f1cefba3040a6c7`. The surviving `/tmp/rpf-native254/bin/Debug/net10.0` framework DLLs were frozen into `/tmp/rpf-content257/baseline/refs`; every input hash is recorded. An initial attempt to snapshot the Skia test output raced its rebuild, so that copy was replaced before baseline builds or execution. The exact baseline hash above was then verified. This is a binary comparison against a verified historical cache, not a claim that its entire source tree was recreated.

The same final probe against the baseline JIT passes the three TextBlock cases and fails the other three: plain Run does not return a DependencyObject; Paragraph and FlowDocument retain only their empty root, with one logical node instead of three or four. Their nonzero process exits are preserved in the baseline execution log.

The first corrected native publish exited 1 during native code generation with warnings but no failure diagnostic or binary. Its log is preserved separately. After idle .NET build servers were shut down, the identical publish command succeeded. Resource pressure was observed, but its role in that failure was not established. The initial probe-development JIT log is also retained: it incorrectly rejected Run's normal string logical child. The corrected final probe explicitly verifies that child; it was rebuilt and used unchanged for both final JIT and native comparisons.

## Commands

Saved `Probe.csproj` follows the existing raw-DLL executable template. Copy it and `NativeContentGraphProbe.cs` into a temporary folder outside the repository so repository-wide build imports do not change the probe configuration. `FrameworkDllDirectory` selects a frozen directory containing the nine DLLs listed in the input manifests. The additional package versions are ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13.

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build /tmp/rpf-content257/corrected/Probe.csproj -c Release -p:FrameworkDllDirectory=/tmp/rpf-content257/corrected/refs
DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-content257/corrected/Probe.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory=/tmp/rpf-content257/corrected/refs -o /tmp/rpf-content257/corrected/native

for case in run-text textblock-run textblock-mixed textblock-explicit paragraph-run flowdocument-paragraph-run; do
  DOTNET_PROCESSOR_COUNT=2 dotnet /tmp/rpf-content257/corrected/bin/Release/net10.0/Probe.dll "$case"
  DOTNET_PROCESSOR_COUNT=2 /tmp/rpf-content257/corrected/native/Probe "$case"
done
```

Baseline commands replace `corrected` with `baseline`. Execution logs retain each command, complete graph or failure and process exit. Native executable and input hashes are recorded; temporary binaries are not committed. `probe-artifacts.sha256` hashes the final saved C# source, project and native executables. The source/project hashes match the copies actually built in both temporary directories.

## Managed regression evidence supplied by the parent session

The six disjoint cohorts in `test-filters.json` total 2,719 passing cases, zero failed/skipped: PresentationFramework core 1,971, document 382, isolated implicit style 19, focused content/line-height 123, Skia 158 and Media 66. The focused 123 contain 103 prior cases and 20 new cases. Cohort logs and strict framework/test/Skia build logs are saved alongside this receipt. All recorded strict builds have zero warnings/errors. The parent session owns those test runs and the durable queue handoff; this probe task edited only this receipt directory and made no commits.

These are Linux Debug framework inputs with Release probe optimization on net10.0. Windows desktop execution, net11.0, arbitrary derived/custom content types under NativeAOT, broader XAML members, and full WPF/native parity remain outside this evidence. Existing assembly trim/AOT warnings remain unresolved.

Baseline NativeAOT publication also succeeded, retaining four IL2104 and one IL3053 warnings. All six baseline native cases fail with exit 134: Run plain text returns a non-DependencyObject, Paragraph and FlowDocument expose empty graphs, and all three TextBlock cases throw unknown TextBlock.Inlines. `baseline-native-execution.txt` preserves every failure. Corrected native execution passes all six cases using identical final probe source. In JIT execution logs, subprocess return -6 means SIGABRT (equivalent shell exit 134).

The content-name oracle is pinned to WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: [Run.Text content attribute](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Run.cs#L17), [Paragraph.Inlines content attribute](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Paragraph.cs#L17), [FlowDocument.Blocks content attribute](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FlowDocument.cs#L60), and [TextBlock.Inlines content attribute](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextBlock.cs#L39).

The following [span261 cohort](../span261/README.md) extends verified content graphs to Span, Bold, Italic, Underline and Section, including fresh native parsing.
