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

## Enter handler comparison

On Windows x64 with genuine WindowsDesktop 11.0.0, an isolated TUnit fixture passed one test covering a nonempty item split and an empty item exit (no skips). The fixture hosted an editor in an unshown HwndSource and called WPF's internal TextEditorTyping.HandleEnterBreakForRichText through reflection, because the routed Enter command was a no-op in that host. Splitting `ab` after `a` produced two items containing `a` and `b`; the second item retained FontSize 24, BorderThickness 2 and the identical blue brush. Enter in an item containing only an empty Run removed the list and left one standalone paragraph. This corroborates the existing EnterCopiesEveryLocalValueOfTheListItem and EnterInAListItemWithAnEmptyRunLeavesTheList regression expectations; it does not verify physical keyboard dispatch or focus readiness. The reflection is confined to the discarded native fixture, with no production change. The TRX is under ignored artifacts/listitem167. No production timing or allocation claim is made.

### Cross-platform item checks

The [managed matrix](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/51245421816) passed 1,138 fixed and flow tests per target, with no skips. The six TRX reports for Windows, Ubuntu and macOS on x64 and Arm64 each record passes for the two Enter tests above, shared Block property identities, removing a marker with Backspace, copying local values on indentation, retaining values on outdent, Delete across nested items and rejecting a caret stop in an empty list. This closes the item contract. List marker positioning with explicit line height and inline objects remains separate.

## Explicit paragraph line heights

A separate Windows Desktop 11.0.0 paginator comparison used two Arial 16 DIP paragraphs in a numbered list. With `MaxHeight`, explicit heights 8, 24 and 48 DIP retained the first text and marker baseline at 14.746667 DIP; the second baselines were 33.146667, 38.743333 and 62.743333 DIP. With `BlockLineHeight`, the corresponding first baselines were 6.413333, 19.236667 and 38.47 DIP, and the second baselines were 14.413333, 43.236667 and 86.47 DIP. Text and marker baselines agreed in all six native cases.

The exact-height baseline is the natural baseline multiplied by the explicit height divided by the natural line height, subject to WPF text-unit rounding. The implementation adjusts text drawing origins and uses that adjusted baseline for markers while retaining the explicit line advance and hit-test line box. `ExplicitListLineHeightTests` passes all nine cases on Windows x64 and Fedora 45 x64 under .NET 10 and .NET 11, with no skips, including three exact-height cases with mixed run sizes. A native extension with Arial 16 and 32 DIP runs confirms their common exact-height baseline. The subsequent mixed-size MaxHeight correction is recorded below. Windows Release builds pass without warnings. Fedora executed the same portable assemblies built on Windows; the separate Fedora source build did not yield a retained result. Existing `FlowListLayoutTests` passes 27 cases on Windows .NET 10 and `FlowBlockLayoutTests` passes 13 on Windows .NET 11. The later [focused matrix](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/51281546227) passed all 182 selected tests on Windows, Linux and both Mac architectures.

`ExplicitListLineHeightBenchmarks.ReflowLines` alternates editor widths with 10 or 100 numbered paragraphs at an explicit 24 DIP line height. Setup requires a loaded editor template, so an empty editor cannot satisfy the benchmark. Windows x64 Release measurements compare unchanged production assemblies with the candidate, using the same benchmark, deterministic measurer, six warmups and 18 measured iterations with 300 ms targets, without profilers. Values are mean plus or minus BenchmarkDotNet's reported error, in milliseconds.

| Runtime | Items | Original | Changed |
| --- | ---: | ---: | ---: |
| .NET 10 | 10 | 1.175 +/- 0.0305 | 1.238 +/- 0.0412 |
| .NET 10 | 100 | 11.250 +/- 0.1572 | 11.322 +/- 0.1664 |
| .NET 11 | 10 | 1.191 +/- 0.0572 | 1.184 +/- 0.0583 |
| .NET 11 | 100 | 11.155 +/- 0.5154 | 10.703 +/- 0.3173 |

The initial comparisons all have overlapping error intervals. After profiling, the same cases were timed again with profilers off:

| Runtime | Items | Original | Changed |
| --- | ---: | ---: | ---: |
| .NET 10 | 10 | 1.243 +/- 0.0510 | 1.225 +/- 0.0287 |
| .NET 10 | 100 | 12.055 +/- 0.5176 | 11.796 +/- 0.2161 |
| .NET 11 | 10 | 1.149 +/- 0.0165 | 1.226 +/- 0.0552 |
| .NET 11 | 100 | 11.311 +/- 0.3896 | 11.372 +/- 0.5752 |

Three final comparisons overlap. The final .NET 11 ten-item case has disjoint intervals and a higher changed mean, but its initial pass overlapped with a slightly lower changed mean. Other agents were active on the host, and this inconsistent measurement remains unresolved; no general performance improvement or regression is established. An earlier scratch run lacked the theme assembly and measured an empty editor; those measurements were discarded.

Separate EventPipe traces included setup and 1,000 reflows of 100 items. Sampled stacks with a System.Windows frame (inclusive/self) were 5,728/2,379 before and 6,193/2,565 after on .NET 10, and 5,683/2,387 before and 5,859/2,543 after on .NET 11. These are stack sample counts, not elapsed CPU times, and do not isolate a CPU bottleneck. GcVerbose traces attribute the largest operation samples to RichGlyph instances in AppendTextGlyphs, TextCluster arrays in TextServices.ShapeFormatted, and glyph arrays in AppendLines. AlignLine's existing RichChunk copies accounted for 55.12/56.29 MB before/after on .NET 10 and 60.56/54.58 MB on .NET 11. The candidate reuses that existing copy operation. No allocation tick was attributed directly to ExactBaselineShift. Sampling includes setup and does not prove zero allocations or an allocation improvement; full paragraph reflow continues to allocate geometry and shaping data.
## Mixed-size text with MaxHeight

A further Windows Desktop 11.0.0 paginator comparison used Arial 16 and 32 DIP runs in the first numbered paragraph, followed by an Arial 16 DIP paragraph. At automatic, 8 and 24 DIP line heights, the first marker and both text runs share baseline 29.493333 DIP, the following paragraph starts at 36.796667 DIP, and its text and marker share baseline 51.543333 DIP. At 48 DIP, the first baseline remains 29.493333 DIP and the second becomes 62.743333 DIP.

Normal lines with multiple text partitions now use the maximum run baseline and maximum descent. Each text origin moves to the shared baseline; the line retains its previous minimum advance and can grow to accommodate the combined ascent and descent. The first line exposes that baseline to the marker. Single-partition lines and exact-height baseline scaling keep their existing paths. Four additional TUnit arguments cover automatic and explicit MaxHeight with mixed run sizes. Another backend-metrics case distinguishes combined ascent and descent from maximum font height. Windows Release builds and all fourteen baseline cases pass on .NET 10 and .NET 11; Fedora 45 executes those same portable assemblies and passes all fourteen cases on both runtimes, without skips. Focused Windows .NET 11 regressions pass 27 list-layout, 13 block-layout, four breaking and five paginator-line cases. An optional broad Flow sweep was interrupted during slow figure fuzzing after 187 completed tests without failures; it is not a completed passing sweep. The subsequent cross-platform results above cover the focused cases.
`MixedListBaselineBenchmarks.ReflowLines` reflows 10 or 100 numbered paragraphs with 12 and 24 DIP runs and MaxHeight. The baseline uses the preceding explicit-height correction without the normal mixed-line correction. The .NET 10.0.15 and 11.0.0 runs use Windows x64 Release with concurrent workstation GC, deterministic measurement, six warmups and 18 measured iterations at 300 ms targets, with profilers off. Initial mean +/- reported error in milliseconds:

| Runtime | Items | Before | After |
| --- | ---: | ---: | ---: |
| .NET 10 | 10 | 1.793 +/- 0.1073 | 1.677 +/- 0.0625 |
| .NET 10 | 100 | 18.042 +/- 1.1702 | 16.191 +/- 0.6531 |
| .NET 11 | 10 | 1.683 +/- 0.0980 | 1.722 +/- 0.1047 |
| .NET 11 | 100 | 15.540 +/- 0.5998 | 15.184 +/- 0.5285 |

Separate CPU and GcVerbose captures include setup and 1,000 reflows of 100 mixed-size items. Inclusive/self stack sample counts with a System.Windows frame were 12,966/5,849 before and 9,931/4,778 after on .NET 10, and 11,173/5,265 before and 10,343/4,339 after on .NET 11. These are samples rather than elapsed CPU times and do not isolate a bottleneck. Sampled RichChunk bytes attributed to the existing AlignLine copy were 114.29/112.35 MB before/after on .NET 10 and 119.20/119.82 MB on .NET 11. The largest attributed operation types remain RichGlyph instances from AppendTextGlyphs and TextCluster arrays from ShapeFormatted. No allocation tick was attributed directly to PrepareTextBaseline; this does not establish zero allocation or an improvement. Allocation from ordinary full reflow remains.
After the separate profiles, the same workloads were timed again without profilers:

| Runtime | Items | Before | After |
| --- | ---: | ---: | ---: |
| .NET 10 | 10 | 1.918 +/- 0.0747 | 1.748 +/- 0.1669 |
| .NET 10 | 100 | 18.341 +/- 0.6653 | 16.453 +/- 2.2250 |
| .NET 11 | 10 | 1.445 +/- 0.0912 | 1.766 +/- 0.2327 |
| .NET 11 | 100 | 17.505 +/- 0.7443 | 16.093 +/- 1.2479 |

All final intervals overlap, so final timing is inconclusive. The initial .NET 10 hundred-item intervals were narrowly disjoint with a lower changed mean, but the final comparison overlapped. Other agents were active on the host; these measurements do not establish a performance improvement or regression. Raw traces and benchmark output remain outside the repository.
