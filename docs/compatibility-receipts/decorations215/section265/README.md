# Section clipboard-paste bool receipt

Linux x64, net10.0, 2026-10-24. This receipt covers public CLR `Section.HasTrailingParagraphBreakOnPaste` bool, public XAML schema access and managed fragment interchange. It does not establish operating-system clipboard interoperability, full WPF or PresentationFramework NativeAOT support.

`NativeContentGraphProbe.cs` is a standalone operational C# executable, separate from managed TUnit fixtures. Each fresh process selects one of four cases: Section with no attribute, explicit true, explicit false, or a true root containing a false nested Section. Its first framework operation is `XamlReader.Parse`; it never directly constructs a framework object or references a concrete Section type, content getter, paste-property getter or static dependency-property field. No reflected accessors, `DynamicDependency` roots, linker descriptors or warning suppressions are added.

The probe validates actual ordered logical descendants and depth through `LogicalTreeHelper.GetChildren(DependencyObject)`. It discovers each Run's local Text DP by property name/owner through `GetLocalValueEnumerator`, checks its value with `GetValue`, and checks the string logical leaf. The simple cases require four nodes including `section text`; the nested case requires five nodes including `nested text`.

After checking the original parsed graph, it resolves Section through `XamlReader.GetWpfSchemaContext()` with a namespace/name `XamlTypeName`, then resolves the paste property by string name. The member must be known, have Boolean type, public read/write access, neither read-only nor write-only status, and hidden serialization visibility. `Invoker.GetValue` must return the expected bool. A second parsed root must be distinct and default true; `Invoker.SetValue` toggles and restores the original value while the fresh root and nested false Section retain their own values.

The final probe also compares reflected setter behavior: null coerces to false, explicit true/false assign, and incompatible String (`"False"`), Int32 (`0`) and Object values throw `ArgumentException` with null `ParamName` without changing the property. A wrong owner object must make both getter and setter throw `TargetException`; a null owner must make both throw `ArgumentNullException` with `ParamName` `instance`. RPF's reflected WPF-compatible schema on the first correction's JIT binaries passes all four extended cases (`reflected-invoker-jit-*`); this is not a Windows WPF execution oracle. The initial owner diagnostic and its source are retained in `reflected-owner-oracle-jit-*` and `ReflectedOwnerOracle.cs`. The final baseline and corrected comparisons use exactly the same saved extended source/project.

## Frozen baseline

Before the Section correction was built, nine raw DLLs were copied from `/tmp/rpf-span261/corrected/refs` into `/tmp/rpf-section265/baseline/refs`. The baseline PresentationFramework SHA256 is `46394114cc975dd76da47360196b93941e6f51df364a754f65f7fa028c2ced2b`; `baseline-inputs.sha256` records every input. This is a verified historical binary snapshot, not a recreation of its full source tree.

Baseline JIT builds with zero warnings/errors. All four fresh-process cases fail with exit 134: the default case checks its graph successfully, then reports missing paste-property schema; the explicit true, false and nested cases fail public parsing with `Cannot set unknown member 'System.Windows.Documents.Section.HasTrailingParagraphBreakOnPaste'`. Full output and actual process exits are saved in `baseline-jit-execution.txt`.

Baseline NativeAOT publication using the same final source/project succeeds, retains the same four IL2104 and one IL3053 warnings as the final build, and all four cases fail with exit 134 for the same missing/unknown paste member (`baseline-native-*`). Thus both baseline modes exercise the same no-attribute/schema and explicit-attribute failures before any added invoker-contract checks can run.

## First correction and observed trim failure

The first correction's PresentationFramework SHA256 is `5148939e9f894b80ea69f119df8f94563082a897596b615b4042b9dfd030438b`; all nine inputs are in `pre-fallback-inputs.sha256`. Its strict framework and JIT probe builds have zero warnings/errors. All four JIT cases pass the complete graph, value, schema and isolation checks (`pre-fallback-jit-execution.txt`).

Its NativeAOT publication succeeds but every case fails with exit 134 (`pre-fallback-native-execution.txt`). The default case checks the original graph, then fails because the paste property's schema is unknown; the explicit attribute cases fail parsing that unknown member. This concrete failure required canonical typed runtime metadata/invocation for the new bool. The initial source is retained as `PreFallbackNativeContentGraphProbe.cs`; it predates the added null/incompatible-value/hidden-visibility checks, and its content is unchanged from the initial JIT/native executions. The initial logs contain their original `/tmp/rpf-section265/corrected` paths; that temporary directory was moved to `/tmp/rpf-section265/pre-fallback` before final correction work.

## Typed correction and final binary snapshot

The first typed correction's PresentationFramework SHA256 is `c4967eab076d4b1e5a54ba9257d3e2f16e017e569b8562c7ffd54d78c8ce3730`. Its strict net10.0 framework build has zero warnings/errors (`framework-strict-build.txt`). All nine raw inputs were frozen into `/tmp/rpf-section265/corrected/refs` immediately after that build; hashes are in `corrected-inputs.sha256`. The typed canonical bool member retains public read/write, hidden serialization and default-true attribute metadata without rooting reflected CLR accessors. Its directly callable getter/setter preserve the observed reflected null, incompatible-value and wrong-owner exception contracts.

Corrected JIT builds with zero warnings/errors and all four final cases pass exact logical graph/text, Boolean values, schema metadata, setter/error contracts and root-instance isolation (`corrected-jit-execution.txt`).

Corrected linux-x64 NativeAOT publication succeeds and all four final cases pass with exit 0 (`corrected-native-execution.txt`). Successful native publications retain four IL2104 assembly trim warnings (WindowsBase, System.Xaml, PresentationCore and PresentationFramework) and one System.Xaml IL3053 AOT analysis warning. Those assembly-wide warnings remain unresolved; no suppression or reflection root was added. Unlike the preceding span261 receipt, this run required no retry for a transient compiler/PDB failure. Idle build servers were shut down before corrected publication (`build-server-shutdown.txt`); native publications used two CPUs and were coordinated around the managed test compiler slot.

The managed test build subsequently rebuilt framework dependencies and PresentationFramework, changing its output SHA256 to `edba51ac29cc2d78543be1aef8b4fceb7ad793fa131eaa065898d2284cd021be`. The implementation source was unchanged. This binary was not assumed equivalent to the preceding snapshot: all nine current raw DLLs were frozen afresh into `/tmp/rpf-section265/final/refs`, recorded in `final-inputs.sha256`, and the same final probe was rebuilt and rerun. The final JIT build has zero warnings/errors and all four cases pass with exit 0 (`final-jit-*`). Final linux-x64 NativeAOT publication also succeeds and all four cases pass with exit 0 (`final-native-*`), retaining the same four IL2104 and one IL3053 warnings. This final snapshot is the one associated with the parent session's managed cohort evidence.

## Reproduction

Copy the saved project and `NativeContentGraphProbe.cs` into temporary directories outside the repository so repository build imports do not change the standalone project. `FrameworkDllDirectory` selects a frozen nine-DLL input set. Package versions are pinned to ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13. The project explicitly compiles only `NativeContentGraphProbe.cs`.

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build /tmp/rpf-section265/baseline/Probe.csproj -c Release -p:FrameworkDllDirectory=/tmp/rpf-section265/baseline/refs
DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-section265/baseline/Probe.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory=/tmp/rpf-section265/baseline/refs -o /tmp/rpf-section265/baseline/native

ulimit -c 0
for scenario in section-default section-true section-false section-nested-false; do
  DOTNET_PROCESSOR_COUNT=2 dotnet /tmp/rpf-section265/baseline/bin/Release/net10.0/Probe.dll "$scenario"
  DOTNET_PROCESSOR_COUNT=2 /tmp/rpf-section265/baseline/native/Probe "$scenario"
done
```

Final commands replace `baseline` with `final`; `corrected` addresses the preceding intermediate snapshot. Execution receipts preserve commands, full output and actual exits. Runs set the core-file size limit to zero with `ulimit -c 0`. `dotnet-environment.txt` records the SDK/runtime environment. Saved source/project and native executable hashes are recorded in `probe-artifacts.sha256`; temporary binaries are not committed.

## Canonical source and limits

The six disjoint managed cohorts in `test-filters.json` pass **2,769 cases**, zero failed/skipped: PF core 1,971, documents 382, isolated implicit style 19, focused content/line-height/paste 173, Skia 158 and Media 66. The focused cohort includes 15 new tests covering the public property/metadata/schema, custom hidden declarations, valid/invalid public XAML, and clipboard-fragment boundaries through public `TextRange.Load`/`Save` XAML and HTML interchange. These managed tests complement the native operational probe; they do not exercise an operating-system clipboard. Final scoped framework, Skia and test builds report zero warnings/errors. The initial test-build analyzer failures are retained separately; they were corrected without suppression. The PF test-copy assembly hash matches the final `edba51ac…` native input.

The declaration is pinned to WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: [Section paste-property metadata and inverse bool storage](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Section.cs#L53). Its source specifies default true, a public CLR getter/setter, hidden designer serialization and inverse private bool storage. Upstream documents clipboard serialization use on a wrapping root Section; this probe does not simulate an actual clipboard operation.

The framework inputs are Linux Debug binaries and the probe uses Release optimization targeting net10.0. Windows desktop execution, net11.0, arbitrary derived/custom document types, broader XAML members, clipboard behavior and document layout/rendering are outside this receipt. Required repository reactive-memory/Mtpunittest/multi-agent MCP servers and the reactive-memory skill were unavailable in the tool catalog/local skill search. These direct operational probes follow the existing raw-DLL fallback and do not substitute for a TUnit fixture. The parent session owns managed TUnit evidence and queue handoff; this delegated task changes only this receipt directory and makes no commits.
