# Media, fixed documents and projection verification

This batch covers ten entries. The PR matrix must pass on Windows, Linux and macOS before these verification results are accepted. Entries correspond to the outstanding checks for each type. They do not establish equivalence for every rendering path.

| Entry | Evidence |
|---|---|
| MediaClock, MediaPlayer | [Real video, position and script delivery](media-sources.md#playback-verification) for local and HTTP sources. The HTTP case originally failed at source admission with status 6. The packet tests also cover HTTPS, unsupported protocols, relative paths and embedded NULs. |
| GeneralTransform3DTo2D | [WPF 11 projection comparisons](projection-verification.md), including the hosted surface mapping. |
| FixedDocumentSequence | Inline and packaged pagination, document boundaries and navigation, sequence text pointers, insertion positions, selections, word and character movement and UI Automation text ranges. FixedDocument and FixedPage keep their separate interaction and reading-order limitations. |
| PixelShader | Bytecode, stream and URI handling, validation, interpreter and quad cases plus Skia shader rendering. ShaderEffect still needs hardware comparison. |
| TextRunCache | Run reuse and invalidation, span caching, Change and formatter behavior. TextLineBreak retains its separate native state question. |
| Imaging, InteropBitmap | The Windows native comparison passed the 25 WPF observations for bitmap and icon conversion, transformations, errors and shared sections. The POSIX tests borrow the open file descriptor for mapping on Linux and macOS, exercise a live update and reject a short file. |
| InPlaceBitmapMetadataWriter | The JPEG, PNG, TIFF and GIF suites exercise in-place saves, padding and insufficient space, read-only and unsupported cases. Separate metadata query and native color-profile differences stay open. |
| IndexedGlyphRun | WPF 11 classification comparison from December 20, nominal classification and typography, line glyph runs and the timings below. |

## Local execution

Windows x64 and Fedora 45 x64 Release net11.0 passed 1,037 Presentation, 344 Media and 21 Skia cases each without skips. The imaging selection passed 580 cases and skipped three color-profile comparisons on each. The native Windows imaging test passed separately. Decoder tests passed 35 on Fedora and 34 on Windows. Windows skipped the Unix remote-file rejection case because it accepts UNC paths. The two public ASF tests ran on both systems. Windows software shader timing exceeded its one-second limit under coverage instrumentation. The uninstrumented Release selection passed without changing the threshold. [Cell geometry results](table-verification.md) keep native keyboard navigation open.

The managed PR workflow runs these selections and the decoder project on the platform matrix. Windows x64 uses a shared FFmpeg archive pinned by digest. Windows Arm64 still permits fixture skips when compatible native libraries are unavailable. No live TLS, audio device, physical input or GPU equivalence is inferred from these results.

## Indexed glyph timing

Windows x64, same machine and default GC, Release BenchmarkDotNet in process with five warmups and twelve 200 ms iterations. The baseline used eeae362f with only NominalGlyphs and PortableTextLine.Simple restored from 0cd605f7, before the WPF classification change. The comparison used eeae362f unmodified in production. Both timed the same workload with profilers and memory diagnostics off. Time in ns is mean ± half the 99.9% confidence interval. All corresponding intervals overlap, so the timing comparison is inconclusive. This verification adds no formatter code.

| .NET | Characters | List baseline | List current | Format and list baseline | Format and list current |
|---|---:|---:|---:|---:|---:|
| 10 | 10 | 60.16 ± 1.34 | 62.96 ± 6.68 | 2,239.97 ± 89.33 | 2,334.30 ± 98.74 |
| 10 | 100 | 131.61 ± 4.97 | 132.92 ± 5.57 | 8,140.28 ± 1,286.47 | 9,242.36 ± 432.26 |
| 10 | 1000 | 739.42 ± 40.87 | 710.06 ± 11.95 | 105,399.68 ± 1,439.71 | 106,226.11 ± 1,098.50 |
| 11 | 10 | 62.82 ± 12.16 | 58.05 ± 4.39 | 2,147.95 ± 239.30 | 2,357.11 ± 53.06 |
| 11 | 100 | 125.16 ± 9.92 | 131.80 ± 2.37 | 7,814.39 ± 810.26 | 8,736.27 ± 335.63 |
| 11 | 1000 | 681.95 ± 51.92 | 700.57 ± 20.50 | 106,564.67 ± 8,918.33 | 111,607.80 ± 2,983.33 |
