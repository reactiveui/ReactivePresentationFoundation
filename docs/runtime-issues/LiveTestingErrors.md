# Live Testing Errors

## Resolved compilation failure: ServoFramePresenter could not resolve Rect

Status: **Resolved by `2402a2197109fdc327e9f67c2bf1534299e19da2`; external clean-build confirmation against corrected source remains pending.**

- Date: 2026-10-18
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `05f64a0d08148a7be05af5c2b6411ceaf853d058`
- Windows run ID: `upstream-20261018-05f64a0d-win`
- Linux run ID: `upstream-20261018-05f64a0d-linux`

### Expected behavior

The complete multi-target Release solution and fresh SDK package set should compile on Windows and Linux so OperationsDashboard can be published and run by the existing TUnit probe.

### Actual behavior

Native assets and the first-party Servo adapter built successfully on both hosts. The full Release solution then failed with zero warnings and the same four CS0246 errors in `src/RPF.Browser.Servo/ServoFramePresenter.cs:36`:

```text
drawingContext.PushClip(new Rect(0, 0, ActualWidth, ActualHeight));
                                    ^^^^
error CS0246: The type or namespace name 'Rect' could not be found
```

The error occurs for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The file is in namespace `RPF.Browser.Servo`; neighboring framework types use fully qualified `System.Windows` names. No validation-time source edit, additional using, suppression, or retry was applied.

The existing independent pack phase reproduced the same four target-framework errors after producing 19 partial packages at `0.1.0-preview.0.752`. Neither host produced `RPF.Browser.Servo` or `RPF.Sdk`. No historical package set was substituted, so dashboard publish and TUnit execution were correctly skipped.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 450.329 s | Passed, 43 s |
| Servo adapter helper | Passed, 59.582 s | Passed, 9 s |
| Full Release solution | Failed, 4 CS0246 errors; 0 warnings | Failed, 4 CS0246 errors; 0 warnings |
| Fresh SDK pack | Failed; 19 partial packages | Failed; 19 partial packages |
| Dashboard publish | Not reached | Not reached |
| Dashboard TUnit probe | 0 executed | 0 executed |
| Dashboard runtime | Not launched | Not launched |

All 19 partial package nuspecs on each host record the exact frozen commit. The native and adapter fingerprints and built libraries match their manifests. Mtpunittestmcp found no current-run coverage on either host because the dashboard tests did not run.

### Reproduction

From a clean checkout of the frozen commit:

```text
dotnet run --file tools/Build.cs -- native --rid <host-rid>
dotnet run --file tools/BuildServoAdapter.cs
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers
dotnet run --file tools/Build.cs -- pack --allow-partial-native
```

Use `win-x64` or `linux-x64` for `<host-rid>`. Linux also used `-nr:false` for the solution build.

### Required correction and evidence limits

Restore `Rect` type resolution in `ServoFramePresenter.OnRender`, then rerun all four target frameworks on both platforms without suppressing CS0246. Treat the pack failure as propagation of this source error rather than a second defect.

No current dashboard runtime, clipboard behavior, normal application shutdown, or coverage is established at this source. The full test suite, physical input/audio, hardware GPU behavior, the external Servo engine, and other native runtime identifiers remain unverified.

### Source correction follow-up (2026-10-18; local verification passed)

The correction in [`ServoFramePresenter.OnRender`](../../src/RPF.Browser.Servo/ServoFramePresenter.cs) explicitly constructs `new System.Windows.Rect(0, 0, ActualWidth, ActualHeight)` for `PushClip`. This qualifies the intended rectangle type without changing its coordinates, the public API, or control flow. `DrawingContext` has both rectangle and geometry overloads, so target-typed `new` would not provide the same explicit type selection.

| Follow-up evidence | Status |
|---|---|
| Local Release `net10.0` build with normal analyzers | PASS: zero warnings and errors |
| Existing [`ServoFramePresenterTests`](../../tests/RPF.Browser.Servo.Tests/ServoFramePresenterTests.cs) and measured coverage | PASS: 4 tests; changed method 5/5 lines, 2/2 branches |
| Corrected-source Windows/Linux full solution, all four target frameworks | PENDING |
| Corrected-source 21 fresh packages, dashboard publish and non-skipped TUnit probe | PENDING |

Local receipts and scope are retained in the [validation dossier](../validation/servo-rect-build-fix-2026-10-18/README.md).

This follow-up supplements the report published at `7c00bfd6699993faeb41c951e38618d610c33bcd` on 2026-10-18 at 12:48:07 UTC. That report records the external runs against `05f64a0d08148a7be05af5c2b6411ceaf853d058`; original host logs are not included. The reported CS0246 failures and skipped dashboard phases above remain the current external evidence. A local build or focused presenter test cannot establish corrected-source Windows, multi-target, package or dashboard acceptance. The prior Windows clipboard issue remains OPEN/HOLD with unknown cause because this run did not reach that path.

For browser deployment requirements and external-engine limits, see the [browser, media and 3D consumer guide](../consumer/browser-media-and-3d.md).

## Resolved Windows packaging failure: Servo helper locked its own build-task DLL

Status: **Resolved in `05f64a0d08148a7be05af5c2b6411ceaf853d058`.**

- Date: 2026-10-18
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `ef083ccf70188bcbf72e78e5667152936f9c3367`
- Windows run ID: `upstream-20261018-ef083ccf-win`
- Linux run ID: `upstream-20261018-ef083ccf-linux`

### Expected behavior

`dotnet run tools/BuildServoAdapter.cs` should produce the current-source first-party Servo adapter on Windows. The fresh partial-native SDK pack should then complete so OperationsDashboard can be published and run by the existing TUnit probe.

### Actual behavior

The clean Windows validation checkout built native win-x64 assets successfully. The Servo helper then failed before Cargo because its own `.NET Host` process held `build/tasks/SystemWindowsExtensionsOwner/bin/Debug/net8.0/RPF.System.Xaml.Build.dll` open while MSBuild tried to replace it:

```text
warning MSB3026: Could not copy "obj\Debug\net8.0\RPF.System.Xaml.Build.dll" to "bin\Debug\net8.0\RPF.System.Xaml.Build.dll". Beginning retry 10 in 1000ms. The file is locked by: ".NET Host (51188)"
error MSB3027: Could not copy ... Exceeded retry count of 10. Failed. The file is locked by: ".NET Host (51188)"
error MSB3021: Unable to copy file ... because it is being used by another process.
```

The passive process history identifies PID 51188 as the same `dotnet run tools/BuildServoAdapter.cs` invocation, created at 09:14:32 UTC with the validation runner as its parent. The process had exited by the subsequent snapshot. This establishes that the lock occurred within that invocation; it does not establish the internal MSBuild cause. The validator did not retry the command, stop an unrelated process, or change source.

The complete Windows Release solution subsequently passed with zero warnings and zero errors. Fresh packaging then stopped with `Build at least one current-source Servo adapter before packing.` No packages were produced, so dashboard publish, TUnit execution, runtime behavior, normal shutdown, and coverage were not reached on Windows.

Linux independently passed the same source: native and Servo helpers, the complete Release solution with zero warnings and errors, 21 fresh `.743` packages, dashboard publish, and one non-skipped TUnit test. The application exited normally and produced all 55 expected report fields.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 361.817 s | Passed, 26 s |
| Servo adapter helper | Failed, 10 MSB3026 warnings and 2 errors | Passed, 5 s |
| Full Release solution | Passed, 0 warnings and 0 errors | Passed, 0 warnings and 0 errors |
| Fresh SDK pack | Failed; no packages | Passed; 21 packages, version `.743` |
| Dashboard publish | Not reached | Passed, 28 s |
| Dashboard TUnit probe | 0 executed | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Not launched | Passed, 55 positive report fields |

Mtpunittestmcp found no Windows coverage because the test phase did not run. The passing Linux scenario measured 29.47% line coverage (14,752/50,050) and 23.65% branch coverage (6,857/28,989), including 38.28% line coverage for `OperationsDashboard.App`.

### Reproduction

From a clean Windows checkout of the frozen commit with no existing packages or publish output:

```text
dotnet run --file tools/Build.cs -- native --rid win-x64
dotnet run tools/BuildServoAdapter.cs
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers
dotnet run --file tools/Build.cs -- pack --allow-partial-native
```

### Resolution and evidence limits

At the later frozen source, the identical Windows `dotnet run tools/BuildServoAdapter.cs` invocation exited zero in 59.582 seconds. It produced the win-x64 adapter DLL and manifest, whose source fingerprint and binary hash passed independent verification. The log contains no MSB3026, MSB3027, or MSB3021 copy-lock diagnostic. No validation-time retry, process intervention, source edit, or cached adapter substitution was used.

- Resolution source: `05f64a0d08148a7be05af5c2b6411ceaf853d058`
- Windows run ID: `upstream-20261018-05f64a0d-win`
- Servo helper result: passed, 59.582 seconds

The later full solution and pack were blocked by the separate `ServoFramePresenter` CS0246 source failure documented above, so the Windows dashboard and previously reported clipboard path were not exercised. The result establishes that the self-lock did not recur in this invocation; it does not prove the internal cause of the earlier lock. The full test suite, physical input/audio, hardware GPU behavior, the external Servo engine, and other native runtime identifiers remain unverified.

## Resolved compilation failure: BAML tests called a blocking host API

Status: **Resolved in `7399d8ca88900bd096973aa2702617a318fda9a8`.**

- Date: 2026-10-18
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `82fb5c8b87a8717744e84398227a2839474c0829`
- Windows run ID: `upstream-20261018-82fb5c8b-win`
- Linux run ID: `upstream-20261018-82fb5c8b-linux`

### Expected behavior

The full multi-target Release solution should compile without analyzer errors on both hosts before the dashboard smoke scenario is assessed.

### Actual behavior

Both full Release solution builds failed with zero warnings and the same four PSH1313 errors in `tests/RPF.Baml.Tests/BamlLoaderTests.cs`:

- Line 69: `WpfCompatibilityHost.Launch` in `ActivatesOriginalSdkBinary`, for `net10.0` and `net11.0`.
- Line 78: `WpfCompatibilityHost.Launch` in `ActivatesTypedOriginalConnector`, for `net10.0` and `net11.0`.

The analyzer reports that `Launch` blocks and directs the async test methods to call and await `LaunchAsync`. No validation-time fix, suppression, severity change, or retry was applied.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 372.476 s | Passed, 38 s |
| Servo adapter helper | Passed, 61.886 s | Passed, 7 s |
| Full Release solution | Failed, 4 PSH1313 errors | Failed, 4 PSH1313 errors |
| Compiler/analyzer warnings | 0 | 0 |
| Fresh SDK pack | Passed, 21 packages | Passed, 21 packages |
| Dashboard publish | Passed, 22.854 s | Passed, 17 s |
| Dashboard TUnit probe | 0 passed, 1 failed, 0 skipped | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Clipboard exception | Passed, 55 positive report fields |

The fresh package version was `0.1.0-preview.0.714`. Package metadata, consumed cache archives, managed and native publish payloads, and SDK tools were verified against the frozen source on both platforms.

The independent dashboard path continued after the full-solution failure. Linux passed the existing non-skipped TUnit probe and shut down normally. Windows reached the same previously recorded clipboard failure described below.

### Reproduction

From a clean checkout of the frozen commit:

```text
dotnet run --file tools/Build.cs -- native --rid <host-rid>
dotnet run --file tools/BuildServoAdapter.cs
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers
```

Use `win-x64` or `linux-x64` for `<host-rid>`. Linux also used `-nr:false`.

### Resolution and evidence limits

At the later frozen source, both async BAML tests await `WpfCompatibilityHost.LaunchAsync`. The unchanged validation workflow built the complete Release solution on Windows and Linux with **zero warnings and zero errors**; both `net10.0` and `net11.0` BAML test assemblies were emitted. No validation-time source edit, suppression, severity change, or retry was used.

- Resolution source: `7399d8ca88900bd096973aa2702617a318fda9a8`
- Windows run ID: `upstream-20261018-7399d8ca-win`
- Linux run ID: `upstream-20261018-7399d8ca-linux`
- Windows full Release build: passed in 2,130.198 seconds
- Linux full Release build: passed in 2,219 seconds

Fresh packaging produced 21 packages at `0.1.0-preview.0.734` on each host. Publish completed on both platforms, and the Linux dashboard TUnit scenario passed. The Windows clipboard runtime issue remains open below. The dashboard smoke coverage is one scenario rather than the full test suite. Physical input/audio, hardware GPU, the external Servo engine, and other native runtime identifiers remain unverified.

## Resolved Windows dependency failure: pinned WindowsDesktop reference inputs were missing

Status: **Resolved in `82fb5c8b87a8717744e84398227a2839474c0829`.**

- Date: 2026-10-18
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `eaaa28d5f037798663a4f90a01b07ed118dde0cd`
- Windows run ID: `upstream-20261018-eaaa28d5-win`
- Linux run ID: `upstream-20261018-eaaa28d5-linux`

### Expected behavior

The normal restore and build flow should provide every pinned `Microsoft.WindowsDesktop.App.Ref` input declared by the repository, allowing the full Windows Release solution and fresh SDK package set to complete.

### Actual behavior

Windows native and first-party Servo adapter builds passed. The full Release solution then failed with zero warnings and three errors at `build/PresentationCore.GenericForwarders.props:41`:

- `net8.0` could not find `Microsoft.WindowsDesktop.App.Ref/8.0.32/ref/net8.0/PresentationFramework.dll`.
- `net10.0` and `net11.0` could not find `Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0/PresentationFramework.dll`.

The isolated package cache contained the pinned `9.0.21` input with the expected hash. The project restore metadata and source-declared `PackageDownload` requirement were present, but the `8.0.32` and `10.0.13` inputs were absent. No authentication, network, SDK crash, or timeout error was reported.

Fresh Windows packaging repeated the three missing-input failures and added seven cascading MSB4181 errors. It produced only `RPF.Core.0.1.0-preview.0.674.nupkg`, so a usable fresh `RPF.Sdk` set, dashboard publish, TUnit execution, runtime evidence, and coverage were blocked.

Linux independently passed the full Release solution with zero warnings and errors, produced 21 fresh `.674` packages, published OperationsDashboard, and passed its existing non-skipped TUnit probe. The application exited normally and all 55 report fields were positive.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 475.608 s | Passed, 79 s |
| Servo adapter helper | Passed, 111.112 s | Passed, 4 s |
| Full Release solution | Failed, 3 errors | Passed, 0 warnings and 0 errors |
| Fresh SDK pack | Failed; 1 partial package | Passed; 21 packages |
| Dashboard publish | Blocked | Passed, 16 s |
| Dashboard TUnit probe | 0 executed | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Not launched | Passed, 55 positive report fields |

Mtpunittestmcp found no Windows coverage because the dashboard test was blocked. The passing Linux smoke test measured 29.35% line coverage (14,467/49,292) and 23.19% branch coverage (6,591/28,424), including 37.45% line coverage for `OperationsDashboard.App`.

### Reproduction

From a clean Windows checkout with an empty run-specific package cache:

```text
dotnet run --file tools/Build.cs -- native --rid win-x64
dotnet run --file tools/BuildServoAdapter.cs
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers
dotnet run --file tools/Build.cs -- pack --allow-partial-native
```

### Resolution and evidence limits

The later fresh isolated Windows restore produced the pinned `8.0.32`, `9.0.21`, and `10.0.13` inputs, each matching the source-declared SHA256. All four PresentationCore target-framework restore records included all three downloads. Fresh SDK packaging then produced all 21 expected packages, and dashboard publish completed without cache seeding or stale package substitution.

The first resolution run still failed for the separately documented PSH1313 source diagnostics. The subsequent `7399d8ca88900bd096973aa2702617a318fda9a8` validation passed the complete Windows and Linux Release builds with zero warnings and zero errors. The dashboard smoke test still reproduced the separate Windows clipboard issue. Physical input/audio, hardware GPU, the external Servo engine, and the full test suite remain outside the dashboard smoke scope.

## Resolved compilation failure: test sources violated enforced analyzer rules

Status: **Resolved in `eaaa28d5f037798663a4f90a01b07ed118dde0cd`.**

- Date: 2026-10-17
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `8ca5b2130fb2fb8ab3fc66691769a30bd55aa296`
- Windows run ID: `upstream-20261017-8ca5b213-win`
- Linux run ID: `upstream-20261017-8ca5b213-linux`

### Expected behavior

The full Release solution should compile without analyzer errors on Windows and Linux before the freshly packaged SDK is used to publish and test OperationsDashboard.

### Actual behavior

Both clean exact-SHA checkouts built their host-native and first-party Servo adapter assets successfully. The full Release solution then failed because four test files contain **56 distinct analyzer diagnostics**:

| File | Distinct diagnostics | Linux events across four TFMs |
|---|---:|---:|
| `RPF.Presentation.Tests/CollectionRegisteringEventArgsTests.cs` | 10 | 40 |
| `RPF.Presentation.Tests/GroupDescriptionSelectorCallbackTests.cs` | 15 | 60 |
| `RPF.Presentation.Tests/UpdateSourceExceptionFilterCallbackTests.cs` | 15 | 60 |
| `RPF.WindowsBase.Tests/DependencyPropertyNameRegistryTests.cs` | 16 | 64 |

The diagnostics use CA1508, CA1812, PSH1000, PSH1004, PSH1100, SST1107, SST1128, SST1471, SST1485, SST1486, SST1501, SST1513, SST1600, SST2101, SST2202, and SST2221. Representative failures include:

```text
CA1812: internal class ... is apparently never instantiated
CA1508: 'returned is null' is always 'true'
PSH1004: Hoist this constant array into a static readonly field
SST2101: Replace this collection creation with a collection expression
```

Linux reported all 56 diagnostics across `net8.0`, `net9.0`, `net10.0`, and `net11.0`: **224 errors and zero warnings**. Windows reported 104 analyzer events before its other build failures: all 16 WindowsBase locations across four TFMs and all 40 Presentation locations for `net9.0`.

Windows also reported three missing pinned compiler inputs at `build/PresentationCore.GenericForwarders.props:41`. Its isolated package cache lacked:

- `Microsoft.WindowsDesktop.App.Ref/8.0.32/ref/net8.0/PresentationFramework.dll`
- `Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0/PresentationFramework.dll`

The pinned `9.0.21` input was present and hash-verified. Windows therefore finished the solution phase with **107 errors and zero warnings**. Its fresh package phase failed again on the missing `10.0.13` input and produced only `RPF.Core.0.1.0-preview.0.633.nupkg`, so Windows publish and TUnit execution were blocked.

Linux independently produced 21 fresh `.633` packages, published the dashboard, and passed the existing non-skipped TUnit probe. The application exited normally, all 55 report fields were positive, and the supplemental observation also exited zero.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 441.749 s | Passed, 73 s |
| Servo adapter helper | Passed, 77.819 s | Passed, 6 s |
| Full Release solution | Failed, 107 errors | Failed, 224 errors |
| Compiler/analyzer warnings | 0 | 0 |
| Fresh SDK pack | Failed; 1 partial package | Passed; 21 packages |
| Dashboard publish | Blocked | Passed, 19 s |
| Dashboard TUnit probe | 0 executed | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Not launched | Passed, 55 positive report fields |

Mtpunittestmcp found no Windows coverage because the application test was blocked. The passing Linux dashboard smoke test measured 29.46% line coverage (14,330/48,649) and 23.19% branch coverage (6,532/28,166), including 37.45% line coverage for `OperationsDashboard.App`. This covers one dashboard scenario rather than the full solution test suite.

### Reproduction

From a clean checkout of the frozen commit:

```text
dotnet run --file tools/Build.cs -- native --rid <host-rid>
dotnet run --file tools/BuildServoAdapter.cs
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers
dotnet run --file tools/Build.cs -- pack --allow-partial-native
```

Use `win-x64` or `linux-x64` for `<host-rid>`. Linux also used `-nr:false` for the solution build.

### Resolution and evidence limits

The later Linux full multi-target Release solution passed with zero warnings and errors. The later Windows full-solution attempt reported none of the previous 104 analyzer events; its only three errors were the separately documented missing pinned compiler inputs. No validation-time source changes or analyzer suppressions were used.

The pinned-reference and subsequent BAML PSH1313 failures are resolved in `7399d8ca88900bd096973aa2702617a318fda9a8`, where both complete Release builds passed with zero warnings and zero errors. The full test suite was not executed. Physical input/audio, hardware GPU, a real Linux desktop compositor, and the external Servo engine remain unverified.

## Open runtime failure: Windows cannot open the clipboard during the dashboard probe

Status: **Open in `7399d8ca88900bd096973aa2702617a318fda9a8`.**

- Date: 2026-10-18
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `7399d8ca88900bd096973aa2702617a318fda9a8`
- Windows run ID: `upstream-20261018-7399d8ca-win`
- Linux run ID: `upstream-20261018-7399d8ca-linux`

### Expected behavior

The published OperationsDashboard should complete the existing TUnit runtime probe on both platforms. The rich-text probe should copy its selection, record the expected checklist fields, and allow the application to shut down normally.

### Actual behavior

Native assets, the first-party Servo adapter, the complete Release solution, fresh SDK pack, and dashboard publish passed on both hosts. Both full solution builds completed with zero warnings and zero errors. The independent Linux dashboard TUnit probe passed. On Windows, `RichTextBox.Copy()` failed because the native backend could not open the operating-system clipboard:

```text
Windows clipboard publication failed: stage=Open, win32=5, format=None, close_win32=None
System.InvalidOperationException: The operating system clipboard operation failed with native status -6.
```

The stack reaches `DashboardRichTextProbe.cs:63` through `RichTextBox.Copy()`. The backend made 11 attempts within a requested 100 ms wait. The recorded Win32 status is 5 (`ERROR_ACCESS_DENIED`), no clipboard format was selected, and no close-stage error was recorded.

Failed-attempt history records an opener HWND of `0x0` with identity unavailable for every attempt. Caller process 41356 was in session 1. A separately sampled content-owner process, PID 22648, still did not identify the process holding the clipboard open. The validator did not attribute the failure to, or terminate, that process.

The portable application propagated exit code 1 for the probe exception. TUnit failed its existing exit-code assertion at `DashboardApplicationTests.cs:52` after 5.8901765 seconds. There was no hang or timeout; successful dashboard completion was not established. Exit-code propagation remains correct, while the clipboard failure remains open.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 358.047 s; 0 warnings | Passed, 41 s; 0 warnings |
| Servo adapter helper | Passed, 68.410 s | Passed, 6 s |
| Full Release solution | Passed, 2,130.198 s | Passed, 2,219 s |
| Solution warnings | 0 | 0 |
| Fresh SDK pack | Passed, 342.730 s | Passed, 299 s |
| Fresh packages | 21, version `.734` | 21, version `.734` |
| Dashboard publish | Passed, 27.922 s | Passed, 30 s |
| Dashboard TUnit probe | 0 passed, 1 failed, 0 skipped | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Clipboard exception, exit 1 | Passed, 55 positive report fields |

All packages recorded the exact frozen commit. Each run restored first-party packages from its fresh local feed, and consumed package hashes matched the newly packed archives. Packaged and published native binaries matched the validated build manifests.

Mtpunittestmcp measured 28.39% line coverage (14,178/49,935) and 22.16% branch coverage (6,415/28,943) for the failed Windows smoke test. The passing Linux smoke test measured 29.52% line coverage (14,742/49,935) and 23.65% branch coverage (6,844/28,943), including 38.44% line coverage for `OperationsDashboard.App`. These figures cover the single dashboard scenario rather than the full solution test suite.

Native, Servo, compiler, and analyzer output was warning-free on both hosts. Preview-SDK, portable-compatibility, and partial-native messages remained informational.

Linux Xvfb retained its nonfatal missing-keysym warnings plus the existing socket/listener and directory-mode advisories. A supplemental successful application launch reported the expected Wayland-to-X11 clipboard fallback on stdout, had empty stderr, produced all 55 positive report fields, and exited normally within six seconds.

### Reproduction

Build the host native assets and fresh SDK packages, then publish the dashboard for `net10.0`, `win-x64`, `RPFBackend=Portable`, with `RPFApplicationProbeSource` set to `scripts/DashboardApplicationProbe.cs`. Run the filtered TUnit test:

```text
dotnet run --project tests/RPF.App.Smoke.Tests -c Release -f net10.0 -- --treenode-filter /*/*/DashboardApplicationTests/* --minimum-expected-tests 1 --coverage --coverage-output-format cobertura --report-trx
```

Set `RPF_DASHBOARD_APP` to the published dashboard DLL and `RPF_SMOKE_OUTPUT` to an empty run-specific output path before executing the test.

### Required correction and evidence limits

Determine why the Windows clipboard open call still returns Win32 status 5 after the bounded retry and make rich-text clipboard handling deterministic. Preserve the TUnit assertion and rerun the same frozen-source workflow after the correction. The sampled content-owner identity is diagnostic context only; establish the actual opener before attributing the failure to another process.

The Windows application exited with failure code 1 within the 30-second bound, but normal successful checklist behavior is not established because the clipboard exception replaced the expected report. Physical input, physical audio, hardware GPU behavior, independent desktop visual inspection, the external Servo engine, and the full solution test suite remain unverified. Both checkouts remained clean, monitor locks were released, no run-owned processes remained, and the runners did not modify project source.

## Resolved compilation failure: CodeAnalysis attributes bind to System.Windows.Diagnostics

Status: **Resolved in `ef8d0b2834274ffc803d6ec18431f83b57215162`.** Both full Release builds and fresh SDK packs passed without compiler or analyzer warnings.

- Date: 2026-10-17
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `36059808ce942e435b92170d9171fb00a9f84c1a`
- Windows run ID: `upstream-20261017-36059808-win`
- Linux run ID: `upstream-20261017-36059808-linux`

### Expected behavior

The full Release solution and fresh SDK pack should compile on Windows and Linux so the OperationsDashboard can be published and exercised by the existing TUnit application probe.

### Actual behavior

Both clean checkouts built their native and first-party Servo adapter assets successfully. The Release solution then failed with **68 CS0234 errors and zero warnings** on each platform: 17 source locations repeated across `net8.0`, `net9.0`, `net10.0`, and `net11.0`.

`src/RPF.PresentationCore/Diagnostics/VisualTreeChangeType.cs` introduces `System.Windows.Diagnostics`. Relative `Diagnostics.CodeAnalysis` attribute references in PresentationFramework consequently bind beneath that namespace instead of `System.Diagnostics.CodeAnalysis`.

Affected locations:

- `CustomPopupPlacement.cs:9`
- `GridLength.cs:8-14`
- `MediaElement.cs:112,123,134,145`
- `PasswordBox.cs:104`
- `ToolTip.cs:67,71`
- `ToolTipService.Hover.cs:378,379`

Representative diagnostic:

```text
error CS0234: The type or namespace name 'CodeAnalysis' does not exist in the namespace 'System.Windows.Diagnostics'
```

| Phase | Windows | Linux |
|---|---:|---:|
| Frozen checkout | Passed, clean | Passed, clean |
| Native helper | Passed, 337.565 s | Passed, 11 s |
| Servo adapter helper | Passed, 52.514 s | Passed, 2 s |
| Full Release solution | Failed, 577.901 s | Failed, 542 s |
| Solution diagnostics | 0 warnings, 68 errors | 0 warnings, 68 errors |
| Fresh SDK pack | Failed, 30.559 s | Failed, 56 s |
| Fresh packages | Only `RPF.Core` `.495` | Only `RPF.Core` `.495` |
| Dashboard publish | Blocked | Blocked |
| Dashboard TUnit probe | 0 executed | 0 executed |
| Dashboard runtime | Not launched | Not launched |

The fresh partial `RPF.Core` packages record the exact source SHA. No fresh `RPF.Sdk` package was produced, and neither platform used earlier packages or dashboard outputs. Mtpunittestmcp confirmed that no current coverage data exists because the dashboard test phase did not run.

### Reproduction

From a clean checkout of the frozen commit:

```text
dotnet run --file tools/Build.cs -- native --rid <host-rid>
dotnet run --file tools/BuildServoAdapter.cs
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers
dotnet run --file tools/Build.cs -- pack --allow-partial-native
```

Use `win-x64` or `linux-x64` for `<host-rid>`. Linux also used `-nr:false` for the solution build.

### Resolution and evidence limits

The later frozen commit compiled the affected source across all declared target frameworks on both platforms. No suppression or validation-time source modification was used.

Publish, dashboard TUnit execution, runtime behavior, normal shutdown, Xvfb/software rendering, physical input, physical audio, and hardware GPU behavior remain unverified for this source. The external Servo engine was not bundled or verified. Both validation checkouts remained clean, their monitor locks were released, and no run-owned processes remained.

## Resolved checkout failure: case-colliding validation records

Status: **Resolved in `36059808ce942e435b92170d9171fb00a9f84c1a`.** The Windows checkout was clean without bypassing the dirty-checkout guard.

- Date: 2026-10-17
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `8b6583bece7e3c14a5207acadf3a745a97022ac7`
- Source tree: `c64a5426430ef353e92426bd5bf9ab66cd5f3a38`
- Windows run ID: `upstream-20261017-8b6583be-win`
- Linux run ID: `upstream-20261017-8b6583be-linux`

### Expected behavior

The frozen commit should produce a clean detached checkout on both supported hosts so the native helpers, Release solution build, SDK pack, dashboard publish, and dashboard TUnit application probe can run from identical source.

### Actual behavior

The Windows runner completed clone, fetch, and detached checkout successfully, then stopped at its required clean-checkout guard. Git reported three tracked files as modified immediately after checkout. The upstream commit contains three pairs of paths that differ only by filename case:

- `validation/DesignerSerializationOptionsParity/records/Metadata-build.txt` and `metadata-build.txt`
- `validation/MatrixConversionParity/records/final-Metadata-build.txt` and `final-metadata-build.txt`
- `validation/MatrixConversionParity/records/final-Metadata-build.txt.gz` and `final-metadata-build.txt.gz`

The validation NTFS directories have case sensitivity disabled and Git reports `core.ignorecase=true`. For every pair, the physical worktree file hashes to the lowercase path's committed blob and differs from the uppercase path's committed blob. This is a source portability failure on a normal case-insensitive Windows checkout rather than line-ending conversion or an external write.

| Phase | Windows | Linux |
|---|---:|---:|
| Frozen checkout | Blocked by three case collisions | Passed |
| Native helper | Not run | Passed, 46 s |
| Servo adapter helper | Not run | Passed, 3 s |
| Full Release solution | Not run | Passed, 956 s |
| Solution diagnostics | Not assessed | 0 warnings, 0 errors |
| Fresh SDK pack | Not run | Passed, 139 s |
| Fresh packages | Not produced | 19 of 19, version `0.1.0-preview.0.474` |
| Dashboard publish | Not run | Passed, 13 s |
| Dashboard TUnit probe | 0 executed | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Not launched | Passed, four windows and 54 checks |

The Linux checkout remained clean at the exact same commit. Its fresh packages all recorded the frozen SHA, and every restored first-party package hash matched the run-local feed. The actual dashboard probe exited normally under Xvfb. Mtpunittestmcp measured 32.35% line and 25.75% branch coverage for that smoke scope.

The Linux run retained the existing Xvfb infrastructure diagnostics: `/tmp/.X11-unix` mode and Unix listener messages, plus 34 nonfatal missing-keysym warnings comprising 17 identities repeated twice. No compiler or analyzer warnings occurred in any executed Linux phase.

### Reproduction

On a case-insensitive Windows checkout of the frozen commit:

```text
git checkout --detach 8b6583bece7e3c14a5207acadf3a745a97022ac7
git status --porcelain=v1 --untracked-files=all
git ls-tree -r HEAD -- validation/DesignerSerializationOptionsParity validation/MatrixConversionParity
git hash-object -- validation/DesignerSerializationOptionsParity/records/Metadata-build.txt validation/MatrixConversionParity/records/final-Metadata-build.txt validation/MatrixConversionParity/records/final-Metadata-build.txt.gz
```

The status command reports the three uppercase-named files as modified. The hash command returns the blob IDs belonging to their lowercase-named counterparts.

### Resolution and evidence limits

The later frozen commit checked out cleanly on the same case-insensitive Windows validation filesystem. The dirty-checkout guard was retained and passed normally.

The Windows run stopped before native compilation, the Release build, packaging, publish, TUnit, coverage, or application launch. Windows compiler/analyzer warnings and runtime behavior are therefore unassessed for this commit. The preserved clone was not reset or cleaned. The primary checkout remained unchanged, the monitor lock was released, and no run-owned processes remained. Linux used Xvfb/software rendering; physical input, physical audio, hardware GPU behavior, and an external Servo engine remain unverified.

## Resolution verification

Status: **Resolved in `89efbf360a3ec88353a5fbbcb11d7bfbb41c46a3`.**

The later upstream snapshot was validated from separate clean Windows and RPF-Ubuntu checkouts at the same commit. Both `PSH1003` locations compiled across `net8.0`, `net9.0`, `net10.0`, and `net11.0` without suppression or source changes by the validation run.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 334.453 s | Passed, 34 s |
| Servo adapter helper | Passed, 61.686 s | Passed, 8 s |
| Full Release solution | Passed, 1,797.554 s | Passed, 2,088 s |
| Solution diagnostics | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Fresh SDK pack | Passed, 268.478 s | Passed, 274 s |
| Fresh packages | 19 of 19 | 19 of 19 |
| Dashboard publish | Passed, 23.633 s | Passed, 17 s |
| Dashboard TUnit probe | 1 passed, 0 failed, 0 skipped | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Passed, four windows | Passed, four windows |

The fresh package version was `0.1.0-preview.0.427`. Each host resolved `RPF.Sdk` from its run-local feed, and the cached SDK package hash matched the freshly built SDK package. The bounded TUnit probe launched the published dashboard, verified shared live state and controls, observed four windows, and confirmed successful process exit. Mtpunittestmcp measured 34.39% line and 27.57% branch coverage on Windows, and 34.90% line and 28.40% branch coverage on Linux for the dashboard smoke scope.

Linux Xvfb emitted 34 nonfatal missing-keysym warnings: 17 identities repeated twice. It also reported `/tmp/.X11-unix` mode and listener creation messages. These are retained as infrastructure diagnostics; Xkbcomp marked the keysym errors nonfatal and the application probe passed. The missing keysyms were:

- `XF86CameraAccessEnable`, `XF86CameraAccessDisable`, `XF86CameraAccessToggle`
- `XF86NextElement`, `XF86PreviousElement`, `XF86AutopilotEngageToggle`
- `XF86MarkWaypoint`, `XF86Sos`, `XF86NavChart`, `XF86FishingChart`
- `XF86SingleRangeRadar`, `XF86DualRangeRadar`, `XF86RadarOverlay`
- `XF86TraditionalSonar`, `XF86ClearvuSonar`, `XF86SidevuSonar`, `XF86NavInfo`

Two `RPF0004` portable-compatibility notices were informational messages during publish. The Servo adapter passed, but an external Servo engine was not bundled or verified. Physical input, physical audio, and hardware GPU behavior remain outside the Xvfb/software-rendering scope. No desktop visual inspection occurred; runtime evidence comes from the actual published application launched and bounded by TUnit.

Resolution evidence:

- Source tree: `416e6a8b52d8a43abb12dbeb192383543ddb61af`
- Windows run ID: `upstream-20261016-89efbf36-win`
- Linux run ID: `upstream-20261016-89efbf36-linux`
- Linux tracked-source manifest SHA256: `a25db45f10df510d7966c211f375722ab42ce9d85a26e211609a57d14ad61b47`

## Original failure validation

- Date: 2026-10-16
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `a90bb8b1a09778c037f016f0a99dbe02e10eb910`
- Source tree: `0512c2f2ae0db3cbb049777a49c0904886a92d35`
- Hosts: Windows x64 and RPF-Ubuntu 24.04 under WSL2
- SDK: .NET `11.0.100-rc.2.26504.105`
- Configuration: Release, all declared target frameworks

Both hosts used separate clean checkouts at the same frozen commit. Native compilation and the current-source Servo adapter completed successfully. The full solution and fresh SDK pack failed before a dashboard package could be published.

## Result matrix

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 333.516 s | Passed, 34 s |
| Servo adapter helper | Passed, 89.488 s | Passed, 15 s |
| Full Release solution | Failed, 1,684.704 s | Failed, 1,874 s |
| Solution diagnostics | 0 warnings, 8 errors | 0 warnings, 8 errors |
| Fresh SDK pack | Failed, 296.705 s | Failed, 274 s |
| Fresh packages | 13 of 19 | 13 of 19 |
| Dashboard publish | Blocked | Blocked |
| Dashboard TUnit tests | 0 executed | 0 executed |
| Dashboard runtime | Not launched | Not launched |

NETSDK1057 preview-SDK notices were informational. The warning audit found no compiler or analyzer warnings in any executed phase.

## Errors

### PSH1003 in RPF.Platform.Rust

`src/RPF.Platform.Rust/RustWpfWindow.cs(351,78)`

```text
'bounds' is passed by 'in' reference but 'Rect' is not a readonly struct, so member accesses copy it
```

This occurs in `CreatePopupConfiguration(in Rect bounds, bool activate)` for `net8.0`, `net9.0`, `net10.0`, and `net11.0` on both hosts. It fails the full solution build and is repeated by the fresh package build.

### PSH1003 in RPF.Media.Tests

`tests/RPF.Media.Tests/MediaControlsTests.cs(498,117)`

```text
'rectangle' is passed by 'in' reference but 'Rect' is not a readonly struct, so member accesses copy it
```

This occurs in `CheckPublishedVideo(..., in Rect rectangle)` for `net8.0`, `net9.0`, `net10.0`, and `net11.0` on both hosts.

The eight solution errors on each host are the two source locations repeated across four target frameworks. They are listed here as two unique defects.

## Package and runtime impact

The fresh package version was `0.1.0-preview.0.339`. Both hosts produced these 13 packages:

- `RPF.Baml`
- `RPF.Core`
- `RPF.Native`
- `RPF.PresentationCore`
- `RPF.PresentationFramework`
- `RPF.Reactive`
- `RPF.Rendering`
- `RPF.Rendering.Skia`
- `RPF.System.Xaml`
- `RPF.WindowsBase`
- `RPF.WindowsBase.Facade`
- `RPF.Wpf.Compatibility`
- `RPF.Wpf.Skia`

These six expected packages were not produced:

- `RPF.Platform.Rust`
- `RPF.Linux.DBus`
- `RPF.Media.Rust`
- `RPF.Viewport.Rust`
- `RPF.Browser.Servo`
- `RPF.Sdk`

Because the fresh feed did not contain `RPF.Sdk`, the OperationsDashboard sample could not be resolved and published from the tested source. The existing TUnit dashboard application probe therefore could not execute. Startup, the four dashboard windows, live controls, normal shutdown, physical input, physical audio, and hardware-GPU behavior remain unverified at this commit. Earlier successful pilots used a different source commit and do not establish runtime behavior for this snapshot.

No stale SDK package, analyzer suppression, retry, or source modification was used to bypass the failure.

## Linux runner note

After the Linux package failure, the local metadata helper raised `FileNotFoundError` while trying to audit a log for the skipped dashboard-publish phase. This did not cause either source failure. The original summary and phase logs were preserved, and a separate audit records the intended publish and TUnit phases as blocked. The inactive helper was corrected and its syntax and skip operations were verified without rerunning source phases.

## Reproduction

From a clean checkout of the frozen commit:

```text
dotnet run --file tools/Build.cs -- native --rid <host-rid>
dotnet run --file tools/BuildServoAdapter.cs
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers
dotnet run --file tools/Build.cs -- pack --allow-partial-native
```

Use `win-x64` or `linux-x64` for `<host-rid>`. Linux also used `-nr:false` for the solution build.

## Evidence

- Windows run ID: `upstream-20261016-a90bb8b1-win`
- Linux run ID: `upstream-20261016-a90bb8b1-linux`
- Linux original summary SHA256: `759f0745f11991981e37bef43f6dccd15367a878b02f4adc3cd14720a2d1bee1`
- Linux tracked-source manifest SHA256: `5706e09ecdb19054cb4c56f7bdabb52d7e16596ef5063158fbb993199822090b`

The detailed logs, package hashes, host provenance, and warning audits remain in the local validation evidence. Raw logs and build artifacts are intentionally excluded from this report commit.
