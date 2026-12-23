# Symbol marker advances

The width component now measures the Wingdings glyph used by WPF 11 ListMarkerSourceInfo. Disc uses U+009F, Circle U+00A1, Square U+0071 and Box U+00A7. The measured advance determines the default indent and marker bounds. This initial measurement preceded the glyph drawing change below.

Windows Desktop 11 FormattedText at 10 DIP returned 4.576666666666667 for Disc and Box and 8.91 for Circle and Square. A fixed half-em width cannot represent those results. The production code now passes the same family, character and inherited face traits to the text backend. The measurement backend and installed font still determine the actual advance.

Windows x64 and Fedora 45 x64 each passed all 23 FlowListLayoutTests on Release net11.0 without skips. Four new style cases check the public layout against deterministic glyph measurement. MTP inspected the coverage report. No macOS run was performed locally.

BenchmarkDotNet compared the unchanged source and this change on Windows x64 with the same LayoutSymbolMarkers workload, Release, six warmups and eighteen measured iterations, profilers off. Figures are milliseconds, mean plus/minus half the 99.9 percent confidence interval.

| Runtime | Items | Baseline | Changed |
| --- | ---: | ---: | ---: |
| .NET 10 | 100 | 14.77 ± 0.535 | 13.69 ± 0.194 |
| .NET 10 | 1000 | 127.83 ± 4.583 | 146.79 ± 12.999 |
| .NET 11 | 100 | 10.62 ± 0.407 | 12.15 ± 1.038 |
| .NET 11 | 1000 | 118.73 ± 4.408 | 142.67 ± 11.851 |

The .NET 10 100-item measurement improved and both 1000-item cases cost more. Compilation and other machine activity limit interpretation of these differences. The workload invalidates measure and lays out the actual RichTextBox, including all marker production operations.

List remains open. Baseline alignment requires representing a first-line baseline in RichLayoutBuilder and comparing mixed-size content. Empty list and item positions require native text pointer comparisons. Neither is blocked by missing access, and neither is completed by this width change.
The allocation audit identified per-marker FontFamily and Typeface construction. The final code shares the Wingdings family and retains one current immutable face per live list through a ConditionalWeakTable. Changing inherited face traits replaces it. Cache entries are bounded by live list ownership. Final Windows and Fedora runs each passed 23 tests.

Separate EventPipe CpuSampling and GcVerbose runs used setup followed by 100 relayouts of 1000 items. Documents/editor inclusive and self CPU sample counts were 36838/5423 baseline and 29526/5712 changed on .NET 10, and 30947/21355 baseline and 41465/28699 changed on .NET 11. These aggregate counts include setup and do not identify a timing improvement. The final allocation traces contained no sampled allocation attributed to GetSymbolWidth or SymbolFace, whereas the rejected initial version sampled FontFamily and Typeface construction there. Sampling is not proof of zero allocation. Existing paragraph strings, glyph arrays, chunks and block boxes dominate full relayout allocations. Raw nettrace files are outside the repository under the task scratch directory. Early trace attempts with missing packaged dependencies were discarded.
## Glyph drawing and baseline follow-up

Symbols now render as Wingdings text chunks using the same characters and font traits that determine the width. Vector ellipses and rectangles were removed. Numbered and symbol markers align their own measured font baseline with the greatest text baseline on the first line. A native Windows WPF 11 window containing a 10 DIP run and a 20 DIP run placed the marker and both runs at the identical 18.433333333333334 baseline. The deterministic regression checks the marker shift when a larger run appears on the first line. All 24 list layout tests pass on Windows x64 and Fedora x64, no skips.

The same 6-warmup, 18-iteration benchmark compared this follow-up with the saved original baseline. Updated .NET 10 timings are 13.20 ± 1.074 ms for 100 items and 134.37 ± 9.281 ms for 1000. Updated .NET 11 timings are 12.75 ± 0.694 ms and 133.48 ± 13.813 ms. The 1000-item intervals overlap the original baseline on both runtimes, making those comparisons inconclusive. The .NET 11 100-item case is slower than baseline. Correct glyph production and baseline measurements add work to each layout.

Separate CPU profiles for setup plus 100 relayouts of 1000 items reported inclusive/self counts of 30012/5204 on .NET 10 and 33426/23026 on .NET 11. The original comparable baseline counts were 36838/5423 and 30947/21355. GC traces still attribute most sampled bytes to document symbol snapshots and layout structures. No sampled allocation was attributed directly to CreateMarker, PlaceMarker or GetSymbolWidth in the final output. This sampling does not prove allocation-free layout. Baseline and changed raw traces remain in the ignored scratch directory.

See [empty list insertion](empty-list-insertion.md) and [embedded blocks](list-block-baselines.md) for the separate comparisons. Mixed inline objects, explicit line-height baselines and exact native raster output need broader comparison before removing the List entry.
## Portable symbol selection

The [focused run](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/51232576135) passed 148 list, block and pagination cases on each of Windows, Ubuntu and Intel macOS with no skips before the fallback change. GitHub could not acquire an Apple silicon runner.

On Fedora 45, fontconfig matched Wingdings to Noto Sans. Its character set lacks U+009F. The other three codes produce unrelated punctuation and a letter. A shared family lookup now selects Unicode black circle, white circle, black square and white square (U+25CF, U+25CB, U+25A0, U+25A1) when Wingdings is absent. Measurement and drawing use the same face and character. The change is local to flow lists and preserves explicit application font requests. Tests check the emitted character against the installed family catalog.

The combined candidate passed 235 document and HTTP tests on each of Windows and Fedora, including all four glyph selections. These check characters and positions. The final appearance depends on the installed fonts.

### Final Windows comparison

The fallback build repeated LayoutSymbolMarkers with the same deterministic measurer and BenchmarkDotNet in process. Six warmups and eighteen iterations targeted 300 ms each, with profilers off. The table shows the mean and reported error in milliseconds.

| Runtime | Items | Original | With glyph selection |
| --- | ---: | ---: | ---: |
| .NET 10 | 100 | 11.41 ± 0.475 | 14.06 ± 1.440 |
| .NET 10 | 1000 | 181.81 ± 37.245 | 162.13 ± 21.191 |
| .NET 11 | 100 | 10.54 ± 0.351 | 12.69 ± 1.655 |
| .NET 11 | 1000 | 113.85 ± 3.469 | 116.04 ± 4.923 |

The 100-item cases were slower in this run. Both 1000-item comparisons overlap and are inconclusive. Other builds were active during the measurements.

Separate EventPipe sampled-thread runs included editor creation and 100 relayouts of 1000 items. System.Windows inclusive/self samples were 23876/2555 before and 35062/3827 after on .NET 10 and 16789/14817 before and 26334/23298 after on .NET 11. The GcVerbose samples included about 12.5 and 12.6 GB of Symbol arrays at TextSymbolSnapshot.ChunkBuilder.End on .NET 10, and 14.8 and 14.7 GB on .NET 11. These totals include constructing the editor one paragraph at a time. They cannot be attributed to a single reflow. No reported allocation tick identified the marker methods directly. This does not establish zero allocations.
