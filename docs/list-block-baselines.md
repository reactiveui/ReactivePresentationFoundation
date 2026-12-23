# Embedded blocks at the start of a list item

Windows Desktop 11.0.0 rendered a decimal list on a 500 × 300 DIP page with 45 DIP left padding, a 4 DIP marker offset, Arial at 16 DIP and no page margin. The first item contained a left-aligned 40 DIP wide border inside a BlockUIContainer. The second contained the letter A. The positions below come from the native visual tree and GlyphRun baseline origins.

| Child height | Vertical padding per side | Border per side | Child origin | First marker baseline | Next text baseline |
| ---: | ---: | ---: | --- | ---: | ---: |
| 4 | 0 | 0 | 45, 0 | 4 | 18.7467 |
| 20 | 0 | 0 | 45, 0 | 20 | 34.7467 |
| 60 | 0 | 0 | 45, 0 | 60 | 74.7467 |
| 4 | 5 | 1 | 53, 6 | 16 | 33.7467 |
| 20 | 5 | 1 | 53, 6 | 32 | 49.7467 |
| 60 | 5 | 1 | 53, 6 | 72 | 89.7467 |

The padded cases included a 2 DIP left margin and 3 DIP vertical margins. The page collapsed the top margin. Both numbers began at x = 27.6533 in every case. WPF aligned the first marker to the bottom border even when the marker extended above the first block. The following text retained its own baseline.

RPF previously placed the marker before measuring the child. Layout now waits for the border box height. FlowListLayoutTests.MarkerUsesEmbeddedBlockBottom checks the anchor, baseline and next line under deterministic measurement. Separate [mixed text](list-marker-width-verification.md) and [empty item](empty-list-insertion.md) comparisons cover the other list changes.

## Item commands

A Windows Desktop 11 RichTextBox with AcceptsTab enabled indented the second of two items into a nested list and preserved the list's 19 DIP font size, 3 DIP border and red brush. Outdent restored the two sibling items. Delete at the end of “ab” joined the following “c” into “abc”. Backspace at the beginning of “c” retained two paragraphs under one marker. These observations support the existing RichTextBoxList command tests. The offscreen Enter command did not split the paragraph, so that probe provides no Enter comparison.

## Reflow measurements

BlockListMarkerBenchmarks.ReflowBlocks alternates 640 and 641 DIP editor widths with 10 or 100 embedded blocks. The Windows x64 Release comparison used the original list implementation and the combined list changes with the same deterministic character measurer. BenchmarkDotNet ran in process with six warmups and 18 measured iterations, 300 ms target per iteration, without profilers. Values are mean ± reported error in microseconds.

| Runtime | Items | Original | Combined |
| --- | ---: | ---: | ---: |
| .NET 10 | 10 | 424.3 ± 35.96 | 404.5 ± 29.88 |
| .NET 10 | 100 | 3304.0 ± 270.41 | 3536.5 ± 296.35 |
| .NET 11 | 10 | 376.6 ± 13.40 | 393.1 ± 19.09 |
| .NET 11 | 100 | 3546.1 ± 658.78 | 3035.8 ± 381.26 |

All intervals overlap. Concurrent builds add noise and the reflow comparison is inconclusive. It does not isolate marker creation.

Separate EventPipe sampled-thread traces included setup and 500 reflows of 100 items. Samples with a System.Windows frame (inclusive/self) were 178/101 then 204/137 on .NET 10 and 54/26 then 186/114 on .NET 11. These are stack samples, not elapsed CPU times. Separate GcVerbose traces attributed about 1.4–1.9 MB of sampled byte arrays to SystemFontFaceReader.TryBuildImage during font loading. Symbol snapshot arrays and inherited-property propagation also appeared. No tick in the reported sites was attributed directly to FlushMarker, CreateMarker or LayoutUIContainer. Sampling includes setup and does not establish zero allocations.
