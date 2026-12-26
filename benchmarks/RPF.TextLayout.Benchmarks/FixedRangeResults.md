# Fixed document text through UI Automation

The public viewer text pattern reads a whole document or a prefix, hits the first visible line beneath overlapping layout rectangles and searches for text on the last page. Preparation and layout run outside the timed operation. Use the filter `*FixedRange*Benchmarks*`.

## Timing

Windows x64, Release, in-process BenchmarkDotNet, concurrent workstation GC, six warmups and 16 measured iterations per case. Both builds used the same benchmark DLL with baseline 849ffe9c and changed framework binaries. Timings are means in microseconds ± the half-width of the 99.9% confidence interval. Profilers were off during timing.

| Operation | Pages | .NET 10.0.15 baseline | Changed | .NET 11.0.0 baseline | Changed |
|---|---:|---:|---:|---:|---:|
| Read all | 4 | 1.894 ± 0.0177 | 1.1984 ± 0.0074 | 1.781 ± 0.0132 | 1.1516 ± 0.0040 |
| Read 32 | 4 | 1.860 ± 0.0062 | 0.0591 ± 0.00044 | 1.751 ± 0.0113 | 0.0557 ± 0.00028 |
| Read all | 24 | 10.395 ± 0.1124 | 7.8847 ± 0.0491 | 9.617 ± 0.0421 | 7.5200 ± 0.0662 |
| Read 32 | 24 | 10.712 ± 0.0939 | 0.0594 ± 0.00031 | 9.858 ± 0.0886 | 0.0556 ± 0.00088 |
| Hit | 1 | 8.322 ± 0.1516 | 8.702 ± 0.0939 | 7.258 ± 0.0617 | 8.442 ± 0.0439 |
| Hit | 4 | 7.996 ± 0.0428 | 8.697 ± 0.0898 | 7.313 ± 0.1280 | 8.420 ± 0.0384 |
| Search | 1 | 24.509 ± 0.4189 | 23.851 ± 0.1609 | 24.377 ± 0.2797 | 23.390 ± 0.1008 |
| Search | 4 | 89.694 ± 0.7752 | 90.530 ± 0.3817 | 88.732 ± 0.8327 | 87.022 ± 0.4193 |

The .NET 10 four-page search intervals overlap and the result is inconclusive. Prefix reads stop at the requested length. The final full string has 24,656 UTF-16 units including CRLF versus 24,513 in the baseline. Hit testing takes longer because a point in a later glyph's empty layout area needs another lookup to reach the correct line. The baseline selected text from the wrong line.

## Profiling

Separate EventPipe sampled thread runs combined 200,000 reads alternating between the entire 24-page document and 32 characters, 20,000 hits and 4,000 searches on four pages. Sample counts are self / inclusive. Inlining and sampling change attribution between runs.

| Method | .NET 10 baseline | Changed | .NET 11 baseline | Changed |
|---|---:|---:|---:|---:|
| FixedTextRangeAdaptor.GetText | 5 / 1557 | 150 / 996 | 6 / 1231 | 120 / 987 |
| FixedTextAdaptor.RangeFromPoint | 0 / 140 | 1 / 199 | 0 / 42 | 0 / 224 |
| FixedTextRangeAdaptor.FindText | 0 / 237 | 0 / 296 | 0 / 253 | 0 / 254 |

GCVerbose traces attributed approximately 5.09 GB and 7.07 GB of sampled character arrays to the baseline range adaptor on .NET 10 and 11. The new reader counts and fills the returned string directly. Sampled strings under GetText and GetAutomationText totaled about 4.94 GB on each runtime, consistent with the full results alone needing about 4.93 GB of character storage. The caller owns each returned string. The previous builder and substring path copied the entire document for a short prefix.

On the changed builds, search offset arrays at FindText accounted for about 73 and 88 MB and FlowPosition objects for 58 and 30 MB. They map the searchable text back to document positions. SnapToText accounted for about 8.3 and 4.4 MB of sampled matrices and 4.1 and 1.7 MB of matrix transforms to map the hit to the correct line. Skipping that lookup reproduced the wrong hit. These estimates exclude setup and harness sites and do not measure exact per-call allocations.

## Native comparisons

The Windows WPF 11 and RPF viewers produced matching observations in eight layouts using explicit glyph origins, repeated with page offsets and local baselines. Cases included two columns, reversed heading order, adjacent text, hyphenation, right-to-left runs and page transitions. They covered bounded text, search, selection, movement, formatting, endpoints and 30 screen-pixel hits. A separate probe distinguished literal line feeds within glyph text from structural breaks. Omitting both origins caused native WPF navigation to throw in the probe. RPF retains its inferred origins for that input.
