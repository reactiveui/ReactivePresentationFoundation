# Inline children in list items

A Windows x64 native oracle pinned to Microsoft.WindowsDesktop.App 11.0.0 with roll-forward disabled rendered decimal lists using Arial at 16 DIP. The page measured 500 by 300 DIP, with zero page padding, 45 DIP list padding and a 4 DIP marker offset. The first paragraph contained a 40 DIP wide inline border, optionally followed by A. The second item contained B. Positions were read from GlyphRun baseline origins in the page visual tree.

| Child height | A present | First marker baseline | A baseline | Next marker baseline |
| ---: | :---: | ---: | ---: | ---: |
| 4 | No | 4 | — | 18.7466667 |
| 20 | No | 20 | — | 34.7466667 |
| 60 | No | 60 | — | 74.7466667 |
| 4 | Yes | 14.7466667 | 14.7466667 | 33.1466667 |
| 20 | Yes | 20 | 20 | 38.4 |
| 60 | Yes | 60 | 60 | 78.4 |

An object-only line uses the child's desired height as its baseline and line height. With actual text, the baseline is the maximum of the child height and text baseline; text descent contributes to line height. This evidence covers default baseline alignment and natural line height only. Explicit line height and other inline baseline alignments require separate evidence.

Windows x64 Release net11.0 passed all 33 FlowListLayoutTests without skips, including six new inline cases. The regression cases use deterministic font measurement to check marker placement, text placement and the following item position. BlockListMarkerBenchmarks includes embedded inline paragraphs at 10 and 100 items. The [focused matrix](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/51281546227) subsequently passed all 182 cases on Windows, Linux and both Mac architectures. Timing limits are detailed below.


## Mixed inline reflow measurements

Windows 11 x64, Intel Core Ultra 9 185H, SDK 11.0.100. A scratch BenchmarkDotNet 0.15.8 harness linked the checked-in workload, restricted Inline to true, applied the editor template and failed setup if no template loaded. ReflowBlocks alternated editor width between 640 and 641 DIP for 10 or 100 mixed inline paragraphs. Baseline assemblies came from the unchanged #165 output in RPF-output164; changed assemblies came from commit 4cd4af8f. Both were built in Release and compared in the same session using in-process execution, six warmups, 18 measurement iterations, 300 ms target iteration time and the same default GC configuration. Profilers were disabled during timing. The hosts were .NET 10.0.15 and .NET 11.0.0.

| Runtime | Items | Baseline mean ± error (ms) | Changed mean ± error (ms) |
| --- | ---: | ---: | ---: |
| .NET 10 | 10 | 1.241 ± 0.1155 | 1.208 ± 0.1038 |
| .NET 10 | 100 | 11.909 ± 0.3774 | 11.235 ± 0.9343 |
| .NET 11 | 10 | 1.770 ± 0.5251 | 1.113 ± 0.0911 |
| .NET 11 | 100 | 10.080 ± 1.7417 | 10.246 ± 1.0786 |

Three pairs have overlapping reported intervals and are inconclusive. The .NET 11 ten-item intervals do not overlap, but baseline variability and concurrent machine activity prevent attributing that difference to this change. No speedup or regression is claimed.

Separate EventPipe sampled-thread and GcVerbose captures ran setup plus 1,000 reflows of 100 mixed inline items per runtime and version. Raw traces, reader and logs remain outside the repository at %TEMP%/inline-perf168. CPU samples with a System.Windows frame (inclusive/self) were 5,390/2,920 before and 7,907/4,004 after on .NET 10; 5,035/2,637 before and 6,474/3,628 after on .NET 11. These are sample counts, not measured self or inclusive CPU milliseconds; no bottleneck or CPU regression is established from them. AppendTextGlyphs, dependency property reads and content style lookup were prominent sampled sites. Timing was rerun after changed captures with profilers off.

GcVerbose allocation ticks were attributed to the nearest System.Windows frame. Representative sampled bytes for actual reflow call sites follow; they are approximate samples, not exact allocation totals or retained memory.

| Runtime | Site / allocated type | Baseline sampled MB | Changed sampled MB |
| --- | --- | ---: | ---: |
| .NET 10 | AppendTextGlyphs / RichGlyph | 50.20 | 53.29 |
| .NET 10 | CreateBox / FlowBlockBox | 48.60 | 46.47 |
| .NET 10 | LayoutParagraph / FlowBlockBox | 44.66 | 38.16 |
| .NET 11 | AppendTextGlyphs / RichGlyph | 49.66 | 50.31 |
| .NET 11 | CreateBox / FlowBlockBox | 47.75 | 47.22 |
| .NET 11 | LayoutParagraph / FlowBlockBox | 39.33 | 41.25 |

TextCluster arrays under shaping, RichLayoutBuilder and Typeface under LayoutParagraph also appeared in both versions. Setup and harness events remain in the captures, so their costs have not been isolated; the table reports operation call chains rather than all captured allocation. The new baseline helpers introduce no explicit buffer, delegate or collection allocations. Sampling does not establish zero allocation or prove that measurement callees allocate nothing. Existing layout object allocation remains, and removing it would require a separate ownership and invalidation redesign; this evidence does not claim to resolve that wider work.

## Explicit height with an inline child

A second Windows x64 comparison used the same WPF 11.0.0 paginator with a 30 DIP tall child. Each condition ran both with and without adjoining text. The table gives the marker baseline, child top and start of the next paragraph in DIP. A negative top means the child extends above its line box.

| Strategy | Requested height | First baseline | Child top | Next paragraph, child only | Next paragraph, with text |
| --- | ---: | ---: | ---: | ---: | ---: |
| MaxHeight | 8 | 30 | 0 | 30 | 33.6533 |
| MaxHeight | 24 | 30 | 0 | 30 | 33.6533 |
| MaxHeight | 48 | 30 | 0 | 48 | 47.9967 |
| BlockLineHeight | 8 | 6.4133 | -23.5867 | 8 | 8 |
| BlockLineHeight | 24 | 19.2367 | -10.7633 | 24 | 24 |
| BlockLineHeight | 48 | 38.47 | 8.47 | 48 | 48 |

The editor uses the inline font's baseline ratio for a fixed line and preserves the requested floor on a natural line. The TUnit fixture uses a deterministic square font box. Its tests cover marker and text positions and line advance without relying on installed fonts. The native figures describe Arial. They do not establish identical rounding on other fonts or platforms.

## Fixed-height inline reflow

The Windows x64 Release comparison uses the same BlockListMarkerBenchmarks.ReflowBlocks workload against b746f160 and the integrated changes. A numbered paragraph contains a child of varying height followed by text. The line height is fixed at 24 DIP. Each measurement alternates editor widths and includes measure and arrange. Setup checks that the template loaded. BenchmarkDotNet ran in process with six warmups and 18 measurement iterations targeting 300 ms each. The reported error is half the 99.9% confidence interval. Other processes were active on the host.

| Runtime | Items | Baseline ms | Changed ms |
| --- | ---: | ---: | ---: |
| .NET 10 | 10 | 1.326 ± 0.2482 | 1.251 ± 0.2607 |
| .NET 10 | 100 | 9.615 ± 1.0873 | 12.343 ± 1.6857 |
| .NET 11 | 10 | 1.025 ± 0.0598 | 0.8462 ± 0.0178 |
| .NET 11 | 100 | 10.610 ± 1.1620 | 8.7128 ± 0.72857 |

The .NET 10 intervals overlap for both sizes. The .NET 11 changed means are lower with disjoint intervals, narrowly so for 100 items. Concurrent host load varied between runs. These results do not establish a reproducible improvement.

Separate EventPipe captures cover 1,000 reflows of 100 items. CPU counts below show samples with a System.Windows frame and samples where that frame was the leaf. GcVerbose figures are sampled bytes by type and nearest layout method. The process captures include startup. These two call chains isolate work in the editor but can include initial layout.

| Runtime and build | Inclusive / self samples | RichGlyph in AppendTextGlyphs | FlowBlockBox in CreateBox |
| --- | ---: | ---: | ---: |
| .NET 10 baseline | 5,508 / 2,535 | 58,316,784 | 41,563,840 |
| .NET 10 changed | 6,670 / 3,181 | 51,258,752 | 44,451,504 |
| .NET 11 baseline | 5,614 / 2,596 | 51,375,128 | 48,821,360 |
| .NET 11 changed | 6,525 / 3,078 | 52,116,328 | 43,181,688 |

The glyphs and boxes form the published layout. Reusing them across independent layout results would require changes to their ownership. The new baseline calculations use scalar state. Sampling cannot establish zero allocation.
