# Canonical document content serialization receipt

Linux x64, net10.0, 2026-10-24. The corrected public XAML content members report `DesignerSerializationVisibility.Content` for the eight canonical owners: TextBlock, Paragraph, FlowDocument, Span, Bold, Italic, Underline and Section. This receipt covers public content schema and an operational parsed graph for these exact types. It does not establish full WPF or PresentationFramework NativeAOT support.

`NativeContentSerializationProbe.cs` is a standalone C# operational executable, separate from managed TUnit fixtures. Each of eight fresh processes begins with public `XamlReader.Parse`: inline owners contain one Run, while FlowDocument and Section contain a Paragraph with one Run. No concrete document/control type, content getter, constructor, static DP field, reflected accessor, `DynamicDependency`, linker descriptor or warning suppression is referenced or rooted by the executable. It never calls `GetProperty` or `GetMethod`.

The probe validates the ordered logical graph and depth through `LogicalTreeHelper.GetChildren(DependencyObject)`. It discovers each Run's local Text DP with `GetLocalValueEnumerator`, matching its name and owner-name strings, then reads it with `GetValue` and checks the logical string leaf. TextBlock/Paragraph/Span/Bold/Italic/Underline require three graph nodes; FlowDocument/Section require four. Each case uses its owner's distinct `"<owner> content text"` string.

After graph validation, public namespace/name schema lookup must return a known owner and content member. The member must have the expected declaring owner, public read-only access, InlineCollection or BlockCollection type, and Content serialization visibility. The regular and content-property invokers must return RPF's retained collection; its only child must be the exact object already observed in the logical graph. These collection-reference checks verify RPF's retained-collection behavior. They are not a WPF wrapper-identity promise: the pinned upstream Paragraph and FlowDocument getters create fresh collection wrappers.

## Reflected and known member expectations

The same saved source/project accepts an explicit `reflected` or `known` schema mode. JIT uses `reflected`, where inherited Bold/Italic/Underline Inlines members have Span as their declaring owner. NativeAOT uses `known`, where each of those canonical members declares its exact Bold, Italic or Underline owner. All other declaring owners are identical in both modes. Both modes require Content metadata, the correct collection type and actual graph/text.

The exact derived-owner native expectations follow the pinned generated WPF known members: [Bold lines 4322–4336](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Baml2006/WpfGeneratedKnownProperties.cs#L4322-L4336), [Italic lines 5238–5252](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Baml2006/WpfGeneratedKnownProperties.cs#L5238-L5252), and [Underline lines 6510–6524](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Baml2006/WpfGeneratedKnownProperties.cs#L6510-L6524). Those delegates cast to their exact declaring owner before accessing Inlines. RPF's typed fallback now uses the same distinct casts. The probe exercises valid owners; it makes no claim that reflected and known getters have identical wrong-owner exceptions.

The initial JIT diagnostic applied the exact-owner expectation to inherited reflected members. Its three derived cases failed at that expectation, while Paragraph/FlowDocument failed at Visible serialization metadata. That diagnostic and its saved initial source remain in `initial-jit-declaring-owner-diagnostic.txt` and `InitialContentSerializationProbe.cs`; its provisional expectations are superseded by the explicit modes in the final saved source and all final comparisons.

## Frozen input snapshots and results

The baseline was copied before this correction from `/tmp/rpf-section265/final/refs` into `/tmp/rpf-content269/baseline/refs`. Its PresentationFramework SHA256 is `edba51ac29cc2d78543be1aef8b4fceb7ad793fa131eaa065898d2284cd021be`. This is a verified historical binary snapshot, not a recreation of its full source tree. Every one of its nine raw DLL hashes is in `baseline-inputs.sha256`.

Rebuilt with the final saved source/project, baseline JIT has zero warnings/errors: six cases pass, while Paragraph and FlowDocument fail with exit 134 because their serialization visibility is Visible. Baseline linux-x64 NativeAOT publication succeeds with the same four IL2104 and one IL3053 warnings; all eight cases fail with exit 134 because their serialization visibility is Visible. Every baseline case validates its actual graph, declaring-owner expectation, collection type, read-only access and getter/child identity before checking serialization metadata. Full output and actual exits are in `baseline-jit-*` and `baseline-native-*`.

The correction's strict framework build completed with zero warnings/errors before any managed test build. All nine raw outputs were copied into `/tmp/rpf-content269/corrected/refs`; hashes are in `corrected-inputs.sha256`. Its PresentationFramework SHA256 is `52df88bbfae0f96b744dc401063ed76dc0c037847985dbab7bdffdfedd2eda08`.

Corrected JIT builds with zero warnings/errors and all eight fresh reflected-mode cases pass with exit 0 (`corrected-jit-*`). Corrected linux-x64 NativeAOT publication succeeds and all eight fresh known-mode cases pass with exit 0 (`corrected-native-*`). The native publication retains four IL2104 assembly trim warnings (WindowsBase, System.Xaml, PresentationCore and PresentationFramework) and one System.Xaml IL3053 AOT analysis warning. These assembly-wide warnings remain unresolved. Idle build servers were shut down before publication; native compilation used two CPUs and completed before the managed test build was released.

The subsequent managed test build used `BuildProjectReferences=false`. Its copied PresentationFramework DLL and the framework output both retain SHA256 `52df88bb…eda08`, matching the native-proven input (`post-test-build-pf.sha256`). All nine current framework hashes are also recorded in `post-test-build-inputs.sha256`; they match the frozen corrected inputs. Baseline compilation then ran after that managed test build completed.

## Reproduction

Copy the saved source/project into a temporary directory outside the repository so repository build imports do not alter the standalone project. `FrameworkDllDirectory` selects one frozen nine-DLL input set. Packages are pinned to ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13. Only `NativeContentSerializationProbe.cs` is compiled.

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build /tmp/rpf-content269/corrected/Probe.csproj -c Release -p:FrameworkDllDirectory=/tmp/rpf-content269/corrected/refs
DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-content269/corrected/Probe.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory=/tmp/rpf-content269/corrected/refs -o /tmp/rpf-content269/corrected/native

ulimit -c 0
for owner in TextBlock Paragraph FlowDocument Span Bold Italic Underline Section; do
  DOTNET_PROCESSOR_COUNT=2 dotnet /tmp/rpf-content269/corrected/bin/Release/net10.0/Probe.dll "$owner" reflected
  DOTNET_PROCESSOR_COUNT=2 /tmp/rpf-content269/corrected/native/Probe "$owner" known
done
```

Replace `corrected` with `baseline` for the historical input comparison. Execution logs preserve full output and actual per-process exits; `ulimit -c 0` is set for every execution loop. Saved source/project and native executable hashes are in `probe-artifacts.sha256`. `dotnet-environment.txt` records the SDK/runtime environment. Temporary binaries are not committed.

## Canonical declarations and limits

The six disjoint managed cohorts in `test-filters.json` pass **2,788 cases**, zero failed/skipped: PF core 1,971, documents 382, isolated implicit style 19, focused content/line-height/paste/serialization 192, Skia 158 and Media 66. The focused cohort includes the 19 new public content serialization cases. The strict PF, PF test, Skia and Skia test builds report zero warnings/errors. Saved cohort and build logs accompany this receipt. These managed TUnit results complement the standalone native probe.

The new public attributes follow WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: [Paragraph.Inlines](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Paragraph.cs#L64-L70) and [FlowDocument.Blocks](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FlowDocument.cs#L132-L138). Both are public getter-only collections with Content serialization metadata. `canonical-sources.txt` retains source excerpts, exact links and fetched-file SHA256 hashes.

The framework inputs are Linux Debug binaries and the probe uses Release optimization targeting net10.0. Windows desktop execution, net11.0, arbitrary derived/custom types, serialization output round trips, broader XAML members, document layout/rendering and full WPF parity are outside this receipt. Required repository reactive-memory/Mtpunittest/multi-agent MCP servers and the reactive-memory skill were unavailable in the tool inventory/local skill search. The direct operational probes follow the existing raw-DLL fallback and do not substitute for a TUnit fixture. The parent session owns managed TUnit evidence and queue handoff; this delegated task changes only this receipt directory and makes no commits.
