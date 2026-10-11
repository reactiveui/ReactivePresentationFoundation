# .NET 10/11 optimization and validation

Validated on 23 October 2026 with SDK `11.0.100-rc.2.26504.105`, Windows x64 and Ubuntu 24.04 x64 under WSL. This is a scoped implementation and regression record, not certification of complete WPF parity.

## Supported builds

Active runtime and Windows build matrices now contain only .NET 10 and 11. Apple target declarations retain their corresponding .NET 10/11 variants. Compiler/reference downloads, package payload checks, SDK validator locations, dashboard projects and their Microsoft SDK baselines, and CI follow this matrix. Historical validation records remain historical.

`RPF.System.Xaml` was packed and its archive inspected: managed assets are under `lib/net10.0` and `lib/net11.0`, and its ownership validator is under `buildTransitive/tools/net10.0`. There are no .NET 8/9 assets in this newly packed archive.

## Changes

- `SkiaTextLayout` shares bounded scratch storage across shaped runs. Up to 256 glyphs use the stack; larger runs rent buffers and return them in `finally`. Ink measurement requests bounds without allocating an unused widths array. Measurement-only layout creation retains no new glyph arrays. Tests cover 16, 256, 257 and 4,096 glyphs, independent native bounds/raster parity, and warmed allocation growth across 64 repetitions. These checks establish allocation behavior, not a wall-clock speedup.
- An internal presentation hook resumes indeterminate ProgressBar feedback before retained drawing replay. Public WPF signatures are unchanged.
- Shared ButtonBase, CheckBox and ToolTip pens freeze their resource graphs before publication, permitting reads from other dispatcher threads.
- The namespace-export test loads an isolated fixture assembly rather than a second copy of the running test assembly. Geometry assertions check rendered content and retained source identity. Focus raster tests establish input modality explicitly; rich-text rectangle tests use UTF-16 text offsets rather than TextPointer symbol distances.
- Dependency identity repair retries Windows access/sharing/locking failures at 20 ms intervals for at most one second. Each retry rereads and validates the current document. Persistent access failures still report `RPF0012`, and temporary files are removed. Tests hold real file handles through both release and timeout cases.

## Microsoft WPF observations

The official WPF executables were run independently on both installed runtimes. The exact animation expectations differ by runtime:

| Observation | .NET 10 WPF | .NET 11 WPF |
| --- | --- | --- |
| Decimal key-frame interpolation at one-third | `0.333333333333333` | `0.3333333333333333148296162562` |
| Decimal paced midpoint | `3.999999999999998` | `3.9999999999999998889776975372` |
| Decimal additive/cumulative result | `12.999999999999998` | `12.999999999999999888977697537` |
| Int16 minimum-to-maximum midpoint | `0` | `-1` |

The tests retain exact assertions for each runtime. RPF animation arithmetic was not changed.

An independent Microsoft WPF brush/pen probe produced `brushChanges=2;penChanges=2;total=4` after changing a shared brush's color and opacity. RPF retains those separate resource notifications. The matching Skia expectation is four notifications, consistent with the existing Media transaction tests and WPF's [Freezable change propagation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Freezable.cs).

Oracle sources and receipts from this run are in local `artifacts/optimization/wpf-notifications` and `artifacts/optimization/wpf-animation-oracle`.

## Native AOT scope

`RPF.Core` enables `IsAotCompatible`, including AOT/trimming analysis. Its actual source-generated TUnit suite was published with Native AOT and executed successfully on Linux x64 for both .NET 10 and 11. CI includes the same two native test jobs.

Reproduce on Linux with the pinned SDK, .NET 10 runtime, GCC and native development libraries installed:

```sh
dotnet publish tests/RPF.Core.Tests/RPF.Core.Tests.csproj -c Release -f net10.0 -r linux-x64 \
  -p:PublishAot=true -p:CppCompilerAndLinker=gcc -p:PublishDocumentationFile=false \
  -o artifacts/core-aot/net10.0
./artifacts/core-aot/net10.0/RPF.Core.Tests
```

Repeat with `net11.0`. The published validation executable does not include API XML documentation. Native test execution is behavioral evidence; managed coverage instrumentation does not measure Native AOT machine code. Windows native publication additionally requires the C++ linker, which is absent on this host.

Full portable WPF application AOT remains outside this verified scope. The existing `RPF.System.Xaml` publishing ownership checks remain in force. The repository's documented missing WPF APIs and platform behavior also remain; an SDK switch is not yet sufficient for arbitrary WPF applications.

## Final results

| Validation | Result |
| --- | --- |
| Full Release solution, parallel build in fresh artifact output | Passed, zero warnings/errors |
| Windows Presentation, .NET 10 and 11 | 3,979 passed per target; one existing native-dialog opt-in skip per target |
| Linux Presentation, .NET 11, including symlink behavior | 3,980 passed; one existing native-dialog opt-in skip |
| WindowsBase, .NET 10 and 11 | 776 passed per target |
| SDK, .NET 10 and 11 | 629 passed per target |
| Skia, .NET 10 and 11 | 363 passed per target |
| Native AOT Core, .NET 10 and 11 | 34 passed per target |
| Build tasks, .NET 11 | 38 passed |
| Mixed drawing resource transactions, .NET 11 | 4 passed |

The Windows presentation commands select every test except `SymbolicLinksRespectDereferenceOption`, which was validated under Linux as requested because this Windows account lacks symlink creation privilege. No assertion or production diagnostic was suppressed. The existing native-dialog test requires an isolated Linux display and `RPF_FILE_DIALOG_NATIVE_TESTS=1`.

Current-run reports are under local `artifacts/optimization`. The Mtpunittest MCP server inspected fresh Cobertura reports: optimized Draw/GetInkBounds/CopyGlyphs/GetMaximumGlyphCount paths have 100% line and branch coverage; the complete SkiaTextLayout class has 94.59% line and 91.67% branch coverage. Dependency identity repair has 100% line and branch coverage, including retry and permanent-error behavior.
