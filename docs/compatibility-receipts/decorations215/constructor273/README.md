# Document one-child constructor compatibility receipt

Linux x64, net10.0, 2026-10-24. This receipt covers the already implemented `Span(Inline)`, `Bold(Inline)`, `Italic(Inline)`, `Underline(Inline)` and `Section(Block)` overloads. Null inline children now create empty owners. A null Section block throws `ArgumentNullException` with `ParamName == "block"`. Valid children retain their exact identity and logical owner, and the existing RPF formatting defaults remain intact.

The public parameter and collection getter nullability also follows the actual .NET 10 WPF reference assembly: these members are nullable-oblivious (`Unknown`), rather than annotated non-null. A separate compile-only consumer checks this C# contract; run-time null behavior and compile-time nullability are distinct evidence.

## Upstream source and actual reference metadata

The canonical WPF source is pinned to commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: [Span](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Span.cs#L41-L65), [Bold](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Bold.cs#L55), [Italic](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Italic.cs#L55), [Underline](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Underline.cs#L55) and [Section](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Section.cs#L41-L46). Span conditionally adds a non-null child; the three derived constructors delegate to Span. Section explicitly validates its `block` argument. `canonical-sources.txt` records exact source hashes and relevant excerpts. Pointer and range overloads are outside this change.

`ReferenceAnnotationAudit.cs` reads PE metadata directly, including assembly/module/type/method/parameter/property nullable attributes. It does not rely on reflection surviving NativeAOT trimming. The reference input is `/home/engineer/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll`, SHA256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`. `reference-attributes.txt` shows no nullable annotations or nullable context on the five one-child constructor parameters and their enclosing metadata, or on `Span.Inlines` and `Section.Blocks` properties/getters. Their C# nullability is therefore Unknown.

`candidate-before-attributes.txt` records the incorrect RPF non-null contexts. `candidate-after-attributes.txt` records the corrected absence of those contexts on the same members. CLR signature token values differ between assemblies and are not interpreted as nullability flags. This audit concerns the listed signatures only.

## Direct operational probe

`NativeConstructorProbe.cs` is a standalone C# executable, separate from managed TUnit fixtures. It intentionally constructs the five concrete framework types through their public C# API. Each owner runs in a fresh process, with three reported checks:

- Null constructor: the four inline owners must be empty and preserve formatting; Section must throw `ArgumentNullException("block")`.
- Valid child: the collection contains exactly the original Run or Paragraph, its `Parent` and `LogicalTreeHelper.GetParent` are the owner, and inline text and formatting remain correct. Section retains its existing paste flag default.
- Default constructor: the owner is empty and existing formatting or paste defaults remain correct.

Formatting checks preserve RPF's existing behavior: normal weight/style for Span, bold weight for Bold, italic style for Italic, and a single underline decoration for Underline. These checks are preservation evidence for this correction; they do not establish WPF style/layout equivalence.

The operational harness deliberately uses `null!` to reach the baseline's run-time behavior despite its incorrect non-null annotation. It does not establish the C# nullable contract. The separate consumer contains no null-forgiving operators. No linker descriptors, `DynamicDependency`, reflection roots or trim/AOT warning suppressions were added.

This direct-constructor probe is not reflection-free XAML construction proof and makes no claim about arbitrary XAML parsing, native CLR metadata availability, arbitrary custom types, rendering/layout or full WPF/PresentationFramework NativeAOT support.

## Frozen inputs and observed results

Both frozen snapshots contain all nine raw framework DLLs. `baseline-inputs.sha256` and `corrected-inputs.sha256` record every input hash. Baseline comes from the previous corrected content269 snapshot, `/tmp/rpf-content269/corrected/refs`; its PresentationFramework SHA256 is `52df88bbfae0f96b744dc401063ed76dc0c037847985dbab7bdffdfedd2eda08`. This is a verified historical binary snapshot, not a recreation of its entire source tree.

The strict corrected net10.0 PresentationFramework build completed with zero warnings/errors before any managed test build (`pf-build.txt`). Its nine outputs were copied to `/tmp/rpf-constructor273/corrected/refs`; PresentationFramework SHA256 is `faf1bd9c5e22785b5dc97387176509830243a32dfdee27bb7f0528f5d54a12cd`. Corrected JIT compilation has zero warnings/errors. All five fresh JIT processes and all five fresh linux-x64 NativeAOT processes pass all three checks each and exit 0.

Baseline JIT compilation has zero warnings/errors. All five baseline processes fail only the null-constructor check and exit 1: four inline constructors throw with parameter `item`, and Section also reports `item` instead of `block`. Their valid-child and default-constructor checks pass. Baseline NativeAOT publication succeeds, retaining the same three IL2104 warnings. Its five processes reproduce exactly the same failures and exit 1. Full final outputs and actual exits are in the saved `baseline-*` and `corrected-*` logs.

Corrected NativeAOT publication succeeds with three IL2104 assembly trim warnings, for WindowsBase, PresentationFramework and PresentationCore. No IL3053 is emitted by this particular direct-constructor graph. The assembly-wide trim warnings remain unresolved. Counts from broader XAML probes must not be inferred from this narrower graph.

The saved project pins ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13. Framework inputs are Linux Debug binaries; the standalone probe uses Release optimization. `dotnet-environment.txt` records the SDK/runtime environment. Temporary binaries are not committed.

## Reproduction

Copy the saved source and project into a temporary directory outside the repository, avoiding repository build imports. `FrameworkDllDirectory` selects a frozen nine-DLL snapshot. The same final source and project are used for baseline/corrected and JIT/native comparisons.

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build-server shutdown
DOTNET_PROCESSOR_COUNT=2 dotnet build /tmp/rpf-constructor273/corrected/Probe.csproj -c Release -p:FrameworkDllDirectory=/tmp/rpf-constructor273/corrected/refs -p:UseSharedCompilation=false -m:1 -nr:false
DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-constructor273/corrected/Probe.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory=/tmp/rpf-constructor273/corrected/refs -p:UseSharedCompilation=false -m:1 -nr:false -o /tmp/rpf-constructor273/corrected/native

ulimit -c 0
for owner in Span Bold Italic Underline Section; do
  DOTNET_PROCESSOR_COUNT=2 dotnet /tmp/rpf-constructor273/corrected/bin/Release/net10.0/Probe.dll "$owner"
  echo "EXIT_STATUS=$?"
  DOTNET_PROCESSOR_COUNT=2 /tmp/rpf-constructor273/corrected/native/Probe "$owner"
  echo "EXIT_STATUS=$?"
done
```

Replace `corrected` with `baseline` for the before comparison. Execution logs preserve the actual status after each process and were captured with `ulimit -c 0`. Corrected native publication/execution completed before releasing the managed test build; the baseline native comparison ran after that build finished. Idle build servers were shut down and publication used two CPUs.

`NullableConstructorConsumer.cs` and `NullableConsumer.csproj` form the unchanged compile-only comparison. Compile that project against the WPF ref directory, baseline refs or corrected refs using `-p:FrameworkDllDirectory=<directory>`. It enables nullable analysis and treats warnings as errors. It contains four literal-null inline calls, four nullable-inline-variable calls, and two Section calls with null or a nullable block. Section's compile-time permissiveness does not promise run-time null acceptance.

Required reactive-memory, Mtpunittest and reactive multi-agent MCP servers and the reactive-memory skill were unavailable in the session's tool/skill inventory; the parent recorded that limitation. These operational executables do not substitute for managed TUnit fixtures. The parent owns managed test evidence, durable queue handoff and commits; this delegated work changes only this receipt directory.

The final identical consumer source compiles against WPF and corrected RPF with zero warnings/errors and exit 0 (`consumer-wpf.txt`, `consumer-after.txt`). Against the frozen baseline it fails with five CS8625 and five CS8604 diagnostics, ten errors total, exit 1 (`consumer-before.txt`). Independent nullable parameters keep each call's compiler flow state separate. The earlier incomplete diagnostic capture is retained as `consumer-before-initial-incomplete-diagnostic.txt`; the final serialized comparison supersedes it.

The strict managed test build has zero warnings/errors (`pf-test-build.txt`); the focused TUnit cohort listed in `focused-test-classes.json` passes 17 tests with zero failed/skipped (`managed-constructor-tests.txt`). Both the test-copied and framework-output PresentationFramework DLLs still match the native-proven SHA256 `faf1bd9c…a12cd` (`post-test-build-pf.sha256`); all nine post-build framework input hashes also match the frozen corrected inputs (`post-test-build-inputs.sha256`). The six disjoint managed cohorts in `test-filters.json` pass **2,805 cases**, zero failed/skipped: PF core 1,971, documents 382, isolated implicit style 19, focused document/content cases 209, Skia 158 and Media 66. The 209-case focused cohort includes the 17 new cases, counted once in this total. Full cohort logs accompany this receipt. The final strict PresentationFramework, PF test, Skia and Skia test builds all have zero warnings/errors. The initial PF test analyzer failure is retained in `pf-test-build-initial-failure.txt`; the corrective build and final results supersede it. Saved source/project, managed probe and native executable hashes are in `probe-artifacts.sha256`.
