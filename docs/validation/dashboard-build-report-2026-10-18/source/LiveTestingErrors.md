# Live Testing Errors

## Current Windows dependency failure: pinned WindowsDesktop reference inputs are missing

Status: **Open in `eaaa28d5f037798663a4f90a01b07ed118dde0cd`.**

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

### Required correction and evidence limits

Correct the Windows restore/build integration so the source-declared pinned `8.0.32` and `10.0.13` WindowsDesktop reference inputs are available in a fresh isolated package cache. Then verify a complete full-solution build, fresh SDK package set, dashboard publish, and non-skipped TUnit runtime probe without cache seeding or stale package substitution.

The Linux dashboard path passed, but it does not validate Windows package restoration or runtime. The earlier Windows clipboard failure was not reached at this source. Physical input/audio, hardware GPU, the external Servo engine, and the full test suite remain outside the dashboard smoke scope. Both checkouts remained clean and no run-owned processes remained.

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

Windows still lacks a clean full-solution result because the pinned-reference failure blocks it. The full test suite was not executed. Physical input/audio, hardware GPU, a real Linux desktop compositor, and the external Servo engine remain unverified.

## Open runtime failure: Windows cannot open the clipboard during the dashboard probe

Status: **Open, most recently reproduced in `e5641bfb3255e053cb5856dcebe9753f9ce96a16`; not reached in `8ca5b2130fb2fb8ab3fc66691769a30bd55aa296`.**

- Date: 2026-10-17
- Repository: `https://github.com/ChrisPulman/ReactivePresentationFoundation.git`
- Frozen source: `e5641bfb3255e053cb5856dcebe9753f9ce96a16`
- Windows run ID: `upstream-20261017-e5641bfb-win`
- Linux run ID: `upstream-20261017-e5641bfb-linux`

### Expected behavior

The published OperationsDashboard should complete the existing TUnit runtime probe on both platforms. The rich-text probe should copy its selection, record the expected checklist fields, and allow the application to shut down normally.

### Actual behavior

Native assets, the first-party Servo adapter, full Release solution, fresh SDK pack, and dashboard publish passed on both hosts. The Linux dashboard TUnit probe passed. On Windows, `RichTextBox.Copy()` failed because the native backend could not open the operating-system clipboard:

```text
Windows clipboard publication failed: stage=Open, win32=5, format=None, close_win32=None
System.InvalidOperationException: The operating system clipboard operation failed with native status -6.
```

The stack reaches `DashboardRichTextProbe.cs:63` through `RichTextBox.Copy()`. The backend made 11 attempts within a requested 100 ms wait. The recorded Win32 status is 5 (`ERROR_ACCESS_DENIED`), no clipboard format was selected, and no close-stage error was recorded.

New failed-attempt history records an opener HWND of `0x0` with identity unavailable for every attempt. Caller process 21196/thread 34192/session `Ok(1)` had HWND `0x2306a6`. A diagnostic sample associated the current clipboard content owner (HWND `0x650602`, process 22648/thread 22656) with an existing `AnyDesk.exe --control` process. Content ownership does not identify the process holding the clipboard open, so this does not establish that AnyDesk caused the failure.

The portable application propagated exit code 1 for the probe exception. TUnit failed its existing exit-code assertion at `DashboardApplicationTests.cs:52` after 3.70 seconds. There was no hang or timeout; successful dashboard completion was not established. Exit-code propagation remains correct, while the clipboard failure remains open.

| Phase | Windows | Linux |
|---|---:|---:|
| Native helper | Passed, 354.874 s; 0 warnings | Passed, 32 s; 0 warnings |
| Servo adapter helper | Passed, 86.596 s | Passed, 5 s |
| Full Release solution | Passed, 2,045.656 s | Passed, 1,870 s |
| Solution diagnostics | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Fresh SDK pack | Passed, 200.942 s | Passed, 290 s |
| Fresh packages | 21, version `.606` | 21, version `.606` |
| Dashboard publish | Passed, 13.453 s | Passed, 32 s |
| Dashboard TUnit probe | 0 passed, 1 failed, 0 skipped | 1 passed, 0 failed, 0 skipped |
| Dashboard runtime | Clipboard exception, exit 1 | Passed, 55 positive report fields |

All packages recorded the exact frozen commit. Each run restored first-party packages from its fresh local feed, and consumed package hashes matched the newly packed archives. Packaged and published native binaries matched the validated build manifests.

Mtpunittestmcp measured 28.44% line and 21.82% branch coverage for the failed Windows smoke test, including 36.02% line coverage for `OperationsDashboard.App`. The passing Linux smoke test measured 29.63% line and 23.35% branch coverage, including 37.53% line coverage for `OperationsDashboard.App`. These figures cover the single dashboard scenario rather than the full solution test suite.

Native, Servo, compiler, and analyzer output was warning-free on both hosts. Preview-SDK, portable-compatibility, and partial-native messages remained informational.

Linux Xvfb retained its nonfatal missing-keysym warnings plus the existing socket/listener and directory-mode advisories. A supplemental successful application launch captured `Wayland clipboard init failed, falling back to X11`; stderr was empty, all 55 report fields were positive, and the process exited normally within six seconds.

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
