# Focus eligibility validation fixture

Portable follow-up retained in the [sealed evidence record](../../docs/validation/focus-eligibility-2026-10-17/README.md). The relocated project compiled with zero warnings/errors in 4.32 seconds, then in 4.03 seconds with frozen linked-test inputs. Runtime acceptance belongs to the private fixture: 115 tests passed; whole changed-member coverage was 346/346 lines and 149/150 branches (99.33%). Those results do not establish this portable project's execution or current-main integration.

The original evidence uses the frozen v1538 actor closure from before upstream XAML changes. Reproduction requires the same six physical assemblies, compatible runtime dependencies, and the exact archived linked test sources used for that execution. For replay of the accepted frozen v1538 actor pre-wrap evidence, set `TestsSourceRoot` to `/tmp/focus-private-v1555-results/linked-tests` (or an equivalent archived root containing `RPF.Presentation.Tests/*.cs` and `RPF.WindowsBase.Tests/DependencyPropertyMetadataTests.cs`). Independent archive verification confirmed all 11 frozen source identities against the corrected third coverage gate, including the older Panel implementation. Do not interpret the manifests as current-main coverage. Both JSON files are byte-preserved copies from `focus-changed-scope-v1537`, retaining the complete changed-member scope and branch denominator.

Set `CandidateDir` explicitly to a directory containing PresentationFramework.dll, PresentationCore.dll, WindowsBase.dll, RPF.WindowsBase.dll, RPF.Core.dll, and System.Xaml.dll. There is no candidate default or source-project reference. `TestsSourceRoot` defaults to `$(MSBuildThisFileDirectory)../../tests`; those current ROOT tests now include later wrap work and require a new actor for validation. A build or run using the default test sources cannot inherit the accepted 115-test claim. The closure test verifies physical output load locations and prints assembly hashes. Package versions are inherited from the repository ancestor `Directory.Packages.props`.

For frozen replay, substitute the extracted `fixture/linked-tests` root for the historical path below and supply matching binaries. From this directory:

```sh
dotnet build FocusEligibilityParityV1583.csproj -c Release -p:CandidateDir=/absolute/path/to/frozen-candidate -p:TestsSourceRoot=/tmp/focus-private-v1555-results/linked-tests
dotnet bin/Release/net10.0/linux-x64/RPF.Presentation.Tests.dll
```

The project preserves the private fixture's nine linked repository test files, Observer helper, closure test, and thirteen additional cases in `FocusedTests/FocusCoverageGaps.cs`. The local build properties preserve net10.0, linux-x64, framework-dependent runtime 10.0.13, disabled roll-forward and apphost, and the private analyzer settings. Original global usings and the supplemental file's PropertyMetadata alias are preserved.

These are focus behavior tests, not a new-public-API official caller fixture. WindowInputDispatcherTests remains outside this six-assembly closure because its genuine Platform.Rust assembly and native rpf_window dependency require separate validation. No full current-main integration claim is made. No binaries, intermediate outputs, or result artifacts are included.
