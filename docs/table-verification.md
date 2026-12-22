# Table verification on 21 December 2026

At baseline eeae362f, the five existing TableCellInheritanceTests were compiled unchanged against genuine Microsoft.WindowsDesktop.App 11.0.0 on Windows x64, targeting net11.0-windows in Release with roll-forward disabled. All five passed without skips.

The assertions cover paragraph alignment inherited from a table cell, paragraph local alignment taking precedence, inherited flow direction, line height and stacking strategy, and default cell values. This corrects the inventory description which says that alignment and flow direction reach paragraphs through layout without property inheritance.

The existing FlowListItemProperties catalog cohort already covers list item properties. Its unchanged scope was not tested again.

A separate STA case arranged a WPF RichTextBox with three 100 DIP columns and zero spacing. A cell spanning two rows with 5 DIP padding and a 1 DIP border inset its text by 6 DIP. The second column started at x=105 on both rows. Its neighbor began at x=205. The final full-width row began at (5, 37.24). The four relative geometry assertions passed.

TabForward and TabBackward reported that they could execute but did not change selection in the disconnected editor, even after dispatcher idle. The navigation comparison needs a focused host. RPF navigation cases pass in the managed selection. Table pagination and list marker positioning remain separate questions.

## Focused editing on Windows x64, 22 December 2026

The comparison used Microsoft.WindowsDesktop.App 11.0.0 with roll-forward disabled. The TUnit fixture opened and activated a window on an STA thread, focused the RichTextBox, waited for dispatcher idle and checked keyboard focus before running the commands. All four navigation tests passed. Moving through six cells in both directions selected only the destination letter. The paragraph break was outside the selection.

All 23 public cell range cases passed against WPF. Fourteen additional comparisons checked range text, selection text, endpoints and the active caret. The document alternated paragraphs and two tables of two rows and three columns. Crossing a table boundary includes the touched row up to its end or back to its first insertion position. An endpoint outside the first table at document start stays outside it. Within one table, the rectangle may include disjoint cells.

Eight replacement and undo observations covered both directions between a paragraph and a cell, across two tables, down one column and across a rectangle. WPF restored the original text selection and active edge after one undo. RPF stores the original symbol positions because two different row boundaries can share a UTF-16 offset. The editor groups clearing the rectangle and inserting replacement text in the same undo unit.

The managed regression cases live in RichTextBoxTableBoundaryTests, RichTextBoxTableTabTests and TextRangeCellRangeParityTests. The private plain text check runs only in RPF. Native comparisons covered Windows WPF. Linux and macOS exercise the managed implementation.

### Regression coverage and performance

Windows x64 and Fedora 45 x64 each passed 1,374 Release tests on .NET 11 without skips. The structural fixtures include the document, selection and undo/redo state. The seven layout changes follow a replacement across a table. Outside tables only Enter changed structural hashes. A separate replay checked all 549 of those changes against the document and selection captured before Enter and after the edit. Undo and redo restored both exactly. Five typing cases retain the same change spans and restore collapsed carets on undo.

BenchmarkDotNet on Windows x64 used the same 50 by 20 table with spans, in-process Release, default GC, six warmups and 18 measured iterations per case, profilers off. Baseline eef39578 used the same workload source. Times are microseconds, mean ± half the 99.9% confidence interval.

| Operation | .NET 10.0.15 baseline | Updated | .NET 11.0.0 baseline | Updated |
| --- | ---: | ---: | ---: | ---: |
| CreateRange | 29.342 ± 0.108 | 22.50 ± 0.183 | 27.794 ± 0.194 | 21.33 ± 0.102 |
| EnterTable | 4.872 ± 0.059 | 14.45 ± 0.153 | 4.691 ± 0.047 | 13.57 ± 0.255 |
| ReverseSelection | 7.602 ± 0.073 | 20.91 ± 0.262 | 7.708 ± 0.109 | 19.82 ± 0.221 |
| CreateRangeAfterSpanChange | 1713.834 ± 19.085 | 1694.78 ± 14.493 | 1598.479 ± 10.093 | 1649.99 ± 43.305 |
| ReadText | 21.771 ± 0.152 | 21.93 ± 0.091 | 21.885 ± 0.108 | 22.05 ± 0.100 |
| ApplyFormatting | 493.028 ± 2.752 | 490.00 ± 2.558 | 476.270 ± 2.355 | 476.69 ± 9.999 |

Ordinary rectangle creation avoids normalizing temporary endpoints. The last three comparisons are inconclusive on both runtimes because the intervals overlap. Entering a table and selecting backwards cost roughly 9 and 12–13 additional microseconds respectively. The baseline omitted row expansion and rectangular editor selection. Returning flat offsets failed the native cases.

Separate EventPipe CPU and GC runs used 8,000 repetitions of EnterTable, CreateRange and ReverseSelection with a live editor. Samples with a Documents or RichTextBox frame (inclusive/self) went from 1,634/277 to 1,714/230 on .NET 10 and 1,509/127 to 1,371/145 on .NET 11. These include setup. GC verbose sampled MB at TextPointer.CreateSymbol went from 22.13 to 25.98 and 23.31 to 26.82 for live pointers, plus 2.24 to 3.62 and 2.34 to 4.59 for weak references. TextRangeEditTables.CreateCellRange accounted for about 2.55 MB of TableCellSelection samples in each updated trace. Live positions track subsequent edits and the rectangle retains disjoint segments. The editor reuses that rectangle for commands. The previous independent cache omitted segments during selection. Sampled totals exclude separately attributed snapshot construction and are approximate, not per-operation allocation counts.
