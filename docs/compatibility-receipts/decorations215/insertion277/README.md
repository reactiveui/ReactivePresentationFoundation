# Inline insertion constructor compatibility receipt

Linux x64, net10.0, 2026-10-24. This receipt covers six public insertion constructors: `Span(Inline, TextPointer)`, `Bold(Inline, TextPointer)`, `Italic(Inline, TextPointer)`, `Underline(Inline, TextPointer)`, `Run(string, TextPointer)` and `LineBreak(TextPointer)`. It also checks the existing `InlineUIContainer(UIElement, TextPointer)` constructor because it shares the corrected symbol-aware insertion helper.

The baseline lacks all six new overloads. The unchanged direct operational source therefore fails to compile against the baseline; there is no baseline runtime or NativeAOT comparison for APIs that did not exist. The separate nullable consumer also records the baseline's old `Run(string)` annotation mismatch.

## Source and nullable reference contract

The canonical WPF source is pinned to `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The saved source excerpts and PE metadata audit accompany this receipt. The actual .NET 10 WPF reference assembly is `/home/engineer/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll`, SHA256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`. The targeted constructor parameters are nullable-oblivious, with no nullable context/parameter attributes. Runtime null acceptance and C# nullable contract are separate evidence.

`NullableInsertionConsumer.cs` enables nullable analysis, has no null-forgiving operators, and is compiled with warnings as errors. It calls all six new signatures using literal nulls and nullable variables, and checks the existing `Run(string)` null contract. Named arguments on the four literal-null span calls select the insertion overload; WPF also exposes two-pointer range constructors, making positional `(null, null)` ambiguous. This receipt makes no range-constructor claim.

`consumer-wpf-initial-ambiguous.txt` retains that initial consumer ambiguity. The final source fixes only overload selection. `consumer-wpf-initial-copy-quota.txt` retains the subsequent interrupted copy-local quota failure. The final compile-only project sets `Private=false` for framework references, consistently for all inputs. The scratch directory was moved to `/home/engineer/.cache/rpf-insertion277` and `/tmp/rpf-insertion277` is a symlink to it. No unrelated build cache or historical snapshot was removed.

The final unchanged consumer compiles against both the WPF reference and corrected RPF with zero warnings/errors and exit 0 (`consumer-wpf.txt`, `consumer-after.txt`). Against the frozen baseline it reports four CS1739 diagnostics for missing named insertion parameters, eight CS1729 diagnostics for missing constructor arities, one CS8625 and one CS8604 for the old `Run(string)` null annotation: 14 errors, exit 1 (`consumer-before.txt`). The initial positional baseline capture is retained as `consumer-before-initial.txt`. `candidate-after-attributes.txt` records the matching nullable-oblivious metadata on the corrected constructor parameters and `Run.Text`; CLR signature tokens are not interpreted as nullable flags.

## Direct operational cases

`NativeInsertionProbe.cs` is a standalone C# executable, separate from the managed TUnit fixtures. It intentionally constructs concrete framework types through direct public APIs. Each of seven constructor kinds runs in a fresh process with seven cases:

- Detached/null arguments: null insertion positions leave empty and populated instances detached; null inline/text/UI payloads produce empty content.
- Attached null payload: insertion still creates the requested inline at an empty paragraph boundary, with correct logical ownership.
- Interior split: insertion at character two of `abcd` retains the original `ab` Run, inserts the new inline, and creates a `cd` Run retaining local size, weight and style. Live anchors on either side survive; editing through the migrated right anchor changes the right Run to `c!d`.
- Four distinct symbol boundaries: `Span.ContentStart` and `ContentEnd` insert within the Span, while `ElementStart` and `ElementEnd` insert beside it in the paragraph. Exact sibling/child ordering, surrounding siblings, payload and logical ownership are checked.

The final two bullets also run through legacy `InlineUIContainer`, covering the shared-helper regression at structural boundaries and interior splits. The operational harness deliberately uses `null!` to reach runtime null inputs; nullable compile evidence comes from the separate consumer without `!`.

Formatting checks here preserve the split Run's local values. They do not infer all WPF defaults or theme/style behavior. No reflection roots, linker descriptors, `DynamicDependency`, reflection-based construction or trim/AOT warning suppressions were added.

This direct-API executable does not prove reflection-free XAML construction, arbitrary XAML parsing, arbitrary custom-type support, broad schema validity, owned-child reparenting, event-exception rollback, layout/rendering parity, native CLR metadata availability or full WPF/PresentationFramework NativeAOT support. Range wrapping is outside this change.

## Frozen inputs and reproduction

The six disjoint cohorts in `test-filters.json` pass **2,858 managed cases**, zero failed/skipped: PF core 1,971, documents 382, isolated implicit style 19, focused API/content 262, Skia 158 and Media 66. The focused group includes 53 new insertion tests once. Final scoped PF, Skia and test builds report zero warnings/errors. The new tests cover both pointer gravities, empty/adjacent spans, empty-Run normalization, live selections and one initialized mutation callback; the product and test-copy PF hashes remain the native-proven `158e94c2…` snapshot. A separate focused run passed 122 cases (53 new plus 69 adjacent regressions); those are not added again to the disjoint total.

The initial new-test run used a whole-document text helper while expecting paragraph content, producing terminal-CRLF expectation failures. The corrected tests use `Paragraph.ContentStart`/`ContentEnd`; no product code was changed for those failures. Two ordinary guard-style analyzer findings in test code were corrected without suppression. Tooling uses a home-filesystem `TMPDIR` after the recorded `/tmp` quota failure; no consumer SDK or project migration setting changed.

`baseline-inputs.sha256` records all nine raw framework DLLs copied from `/tmp/rpf-constructor273/corrected/refs` before product compilation. Baseline PresentationFramework SHA256 is `faf1bd9c5e22785b5dc97387176509830243a32dfdee27bb7f0528f5d54a12cd`. This is a verified historical binary snapshot, not a reconstruction of its full source tree. `baseline-jit-build.txt` records the unchanged direct harness failing with six CS1729 diagnostics, zero warnings and exit 1.

The final strict net10.0 PresentationFramework build has zero warnings/errors (`pf-build.txt`). All nine outputs were frozen in `/tmp/rpf-insertion277/corrected/refs`, recorded in `corrected-inputs.sha256`. Final PresentationFramework SHA256 is `158e94c29c98c48d84b5ce42813eb52df0de65d93f5262e0c3f79b16e6d84563`.

The final JIT compilation has zero warnings/errors and exit 0. All seven fresh JIT processes pass seven cases each (49 total) and exit 0. The linux-x64 NativeAOT publication exits 0; all seven fresh native processes also pass seven cases each (49 total) and exit 0. Full outputs and actual statuses are saved in `corrected-jit-*` and `corrected-native-*`. Native publication/execution completed before the managed test compiler slot was released.

This particular native graph emits **four IL2104** assembly trim warnings (WindowsBase, PresentationFramework, PresentationCore and System.Xaml) and **one IL3053** AOT analysis warning (System.Xaml). These unresolved assembly warnings are preserved in `corrected-native-publish.txt`; they were neither hidden nor suppressed. This graph includes `InlineUIContainer` with a concrete `Border` child, unlike the earlier narrower one-child constructor receipt. Counts from that earlier graph do not apply here.

`source-project-identities.sha256` confirms the final source/project identities across baseline/corrected probe copies and all three compile-only consumer copies. `probe-artifacts.sha256` adds the JIT assembly and native executable hashes. The same final operational source/project was used for the baseline compile control and both corrected execution modes.

`intermediate-inputs.sha256`, `pf-build-intermediate.txt`, `intermediate-jit-*` and `consumer-intermediate.txt` retain an earlier `9294a132…871409` build. That snapshot passed this narrow operational harness but was superseded before native publication when the managed fixture review identified derived-constructor notification aggregation. The final product initializes the derived formatting before the shared insertion transaction ends. The intermediate evidence is not final acceptance evidence, and no native publication used that snapshot.

The saved project pins ReactiveUI.Primitives 9.0.0, Clipper2 2.0.0 and System.IO.Packaging 10.0.13. Framework inputs use Linux Debug output; the standalone probe uses Release optimization. Copy the saved projects/sources outside the repository to avoid repository build imports. Select a frozen nine-DLL snapshot with `FrameworkDllDirectory`.

```sh
mkdir -p /home/engineer/.cache/rpf-insertion277/tmp
TMPDIR=/home/engineer/.cache/rpf-insertion277/tmp DOTNET_PROCESSOR_COUNT=2 dotnet build-server shutdown
TMPDIR=/home/engineer/.cache/rpf-insertion277/tmp DOTNET_PROCESSOR_COUNT=2 dotnet build /tmp/rpf-insertion277/corrected/Probe.csproj -c Release -p:FrameworkDllDirectory=/tmp/rpf-insertion277/corrected/refs -p:UseSharedCompilation=false -m:1 -nr:false
TMPDIR=/home/engineer/.cache/rpf-insertion277/tmp DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-insertion277/corrected/Probe.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory=/tmp/rpf-insertion277/corrected/refs -p:UseSharedCompilation=false -m:1 -nr:false -o /tmp/rpf-insertion277/corrected/native

ulimit -c 0
for owner in Span Bold Italic Underline Run LineBreak InlineUIContainer; do
  DOTNET_PROCESSOR_COUNT=2 dotnet /tmp/rpf-insertion277/corrected/bin/Release/net10.0/Probe.dll "$owner"
  echo "EXIT_STATUS=$?"
  DOTNET_PROCESSOR_COUNT=2 /tmp/rpf-insertion277/corrected/native/Probe "$owner"
  echo "EXIT_STATUS=$?"
done
```

Compile `NullableConsumer.csproj` against the WPF ref directory, baseline refs or corrected refs using the same `-p:FrameworkDllDirectory=<directory>` selection. Idle build servers are shut down only when no compiler is active; all publication/execution uses two CPUs, and execution logs retain actual exits with core dumps disabled.

Required reactive-memory, Mtpunittest and reactive multi-agent MCP servers and the reactive-memory skill were unavailable in the session tool/skill inventory; the parent records this limitation. These operational executables do not replace managed TUnit fixtures. The parent owns managed test evidence, durable queue handoff and commits; this delegated work changes only this receipt directory.
