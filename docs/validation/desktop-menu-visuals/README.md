# Shared menu visuals, SDK pipeline and scoped measurements

The shared DesktopControlLab menu now opens the existing lab/run commands, nests Run actions, provides a checkable stay-open activity toggle and includes a disabled item. OperationsDashboard already links the same `MainWindow*.cs` sources. This section adds the example, four software raster tests, reusable C# measurement sources, direct/Microsoft/source-SDK fixtures and documentation. It changes no Menu product rendering or public API. The existing Partial contract and default Separator sizing feature remain separate.

The validated source is published `d08565f383ed72e83a4370e92cfaa8ca6d7dc4d3` plus exact frozen Binding prerequisites: 17 product paths, manifest `b99c79340e099f4068bfa34bd19906bc435362bb32c4f688a4aa7a78f1d33905`, and 43 current test/validation paths, manifest `cc1030c0b9bbe9ce9f03f691c997956c88cbbe630167cd1a5af5f5420f165c6c`. These prerequisites are not part of this feature's candidate payload. The original source-only 78-path composition and later SDK extension remain separately identified; its earlier README checksum difference preserves the already-published Geometry paragraph.

Eight sequential Release builds passed with zero warnings/errors under the full repository analyzer policy for products/tests/executable probes. The shared libraries use the existing sample consumer policy. A new disk clone started without bin/obj directories; Core, WindowsBase, System.Xaml, PresentationCore, PresentationFramework, Skia and its tests were built locally, followed by the compiler, consumers and probes. No historical managed product or writable old output was reused. BuildProjectReferences=false in subsequent fixture builds uses these fresh local dependencies. The actual SDK import fixture's two backends use the same unchanged 14 canonical C#/XAML files. WindowsWpf generated genuine Microsoft BAML; Portable evaluated the linked Page and generated the actual InitializeComponent partial. The executable SDK probe constructs that real shared window. Local project references/package removal support source admission; packaged SDK-only migration remains unverified.

The initial 826 source inputs stayed unchanged through the first five builds. Three additional SDK fixture build files extended the guard to 829 before the remaining three builds. All 829 inputs and the 14 shared files verify after runtime execution. Complete recursive inventories, including PDBs, hidden files and dereferenced native links, cover eight output directories: 125 Skia, 37 direct probe, 20 direct library, 3 Microsoft library, 5 compiler, 18 SDK portable library, 3 SDK Microsoft library and 35 SDK probe files (246 directory entries). All 28 overlapping managed-copy comparisons match their fresh local actor files. Before/after hashes and complete inventories match. Six post-build Linux native symlinks point to two independently hash-guarded immutable NuGet assets; no runtime bundles or all-RID native copies were imported. The receipt, exact replay commands and archive map identify the concrete sources, runtime paths and preserved bytes.

Four targeted tests passed, followed by the full 159/159 Skia suite with no skips. They inspect checked/unchecked/disabled mark pixels, actual keyboard highlight transfer, nested independently owned Window roots and close-callback replacement pixels. The direction glyph contributes 12 antialiased grayscale pixels in its actual 160×30 row; removing that row's submenu produces zero pixels in the same gutter. The drawing/coordinate diagnostics preserve this negative control. No production arrow change or new rendering API was introduced for the test.

Three fresh source-SDK processes (528414, 528428, 528437) and one separate direct-consumer replay passed the same public probe. Each SDK process observed owner thread 1 and worker 5, 256 worker notifications coalesced into one owner query, and one command execution despite recursive activation. Forced collection outside measurement intervals released the closed owner, item and popup while the external command publisher remained alive, with zero subscribers. The actual activity action changed 36 View pixels, collapsed exactly one previously visible application visual and kept its popup open. Every host closed with its owner. All five PNG hashes match across all four processes; the archive retains one copy of each image and the complete 20-path hash ledger.

Actual shared window, software Skia

Actual Lab popup

Actual nested Run popup

View before the activity action

View after the activity action

Measurements ran on Debian 13 x64/.NET 10.0.12, compiled with SDK 11.0.100-rc.2.26504.105; genuine Microsoft reference assemblies are 10.0.13. Each operation receives 64 warmups. The cached retained-layout case repeats Measure/Arrange on an already-valid slot; it does not measure newly invalidated layout. Checked layout toggles the dependency property, header layout alternates retained strings and performs invalidated layout, and nested-popup cycles include actual ownership checks, open/close and fixture list cleanup. Owner-thread bytes per operation across the three SDK processes were:

| Complete named operation | Measured operations per process | Minimum bytes | Median bytes | Maximum bytes |
| --- | ---: | ---: | ---: | ---: |
| Construct 4 plain checkable items and Menu | 64 | 69,520.375 | 69,520.375 | 69,520.375 |
| Construct 32 plain checkable items and Menu | 64 | 505,496.375 | 505,496.375 | 505,496.375 |
| Construct 128 plain checkable items and Menu | 64 | 2,000,072.75 | 2,000,073 | 2,000,073.625 |
| Cached retained Measure/Arrange | 4,096 | 0 | 0 | 0 |
| Checked-state update plus layout calls | 4,096 | 64 | 64 | 64 |
| Header update plus invalidated layout | 4,096 | 17,704.03515625 | 17,704.0390625 | 17,704.947265625 |
| Nested owned-popup open/close | 128 | 29,352.75 | 29,352.75 | 29,352.75 |

The notification interval records 912 owner bytes (Thread construction/start, dispatch and state reads) and 416 worker bytes (notification loop only) per SDK process. Activation and forced lifetime collection run outside those intervals. Raw JSON retains actual monotonic timing as well as allocations; the three-process summary reports ranges. These are current costs under the recorded machine load, with no baseline speedup, Microsoft performance comparison or universal zero-allocation claim.

The initial test launch aborted before executing a test because the long disk TMPDIR produced a 130-byte Unix socket path above the 103-byte limit. Its original log and exit 134 remain archived. Setting TESTINGPLATFORM_PIPE_DIRECTORY to a shorter private disk directory allowed the unchanged assemblies to run. This infrastructure failure is separate from the passing semantic gates. No further full suites were repeated after the successful final runtime guard checks.

These are actual CPU Skia rasters of managed owner/popup roots with deterministic host geometry. They do not establish Microsoft WPF reference pixels/theme parity, physical input, OS window captures, native hosting, displayed FPS, accessibility, Windows/macOS runtime behavior, complete dashboard startup or native media/viewport execution. Full WPF API and SDK migration claims do not follow from this scoped section.

The orchestrator independently replayed the full 159-test Skia suite and actual source-SDK probe against these exact guarded outputs. All 829 sources, eight runtime inventories, two native targets, 14 shared files and 12 generated Page/BAML-related files passed its before/after checks, including complete file lists. Its five SDK sample PNG hashes match the originals, and the orchestrator visually inspected all five images. The original independent receipt, replay commands, full-suite TRX and SDK observation are archived separately. The additional replay is independent review evidence, rather than another measurement sample in the three-process summary.
