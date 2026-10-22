# Drawing, image and decoration resources — 22 October 2026

The 11-type cohort in `types.txt` has no missing or extra accessible declarations against Microsoft.WindowsDesktop.App.Ref 10.0.13 under the scoped comparison in `api-surface.json`. This includes the newly added drawing/image/effect resource types and repaired ImageSource, TextDecoration, TextDecorationCollection (including its enumerator) and TextDecorations contracts. The method/extensibility audit also has no selected member-contract or missing protected-hook findings; its filtered JSONL receipts are included.

The comparison covers declared public/protected members, explicit interfaces, bases, parameter names/defaults and method/property shape. It excludes most custom attributes, recursive nullable annotations, physical assembly binding and runtime equivalence. Reproduce it with the [C# metadata probe](../symbol-text-pointers-2026-10-22/SurfaceAudit.cs) and project in that directory, passing the .NET reference directory, candidate path list, WPF reference path list and this cohort's `types.txt`. No WPF assembly is executed on Linux.

Both presentation and Skia test projects build with zero warnings and errors on Linux x64, using SDK 11.0.100-rc.2.26504.105 and target net10.0 (`build.txt`, `skia-build.txt`). Commands were `dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore -v:q` and the equivalent command for `tests/RPF.Wpf.Skia.Tests`.

All 148 selected tests passed, with no skips:

| Test class/filter | Passed | Receipt |
| --- | ---: | --- |
| ImageDrawingResourceTests | 3 | image-tests.txt |
| TextDecorationResourceTests | 4 | decoration-tests.txt |
| DrawingGroupTests | 4 | group-tests.txt |
| Rich*Tests | 114 | rich-tests.txt |
| FlowDocumentTests | 9 | flow-tests.txt |
| RgbaImageRenderingTests (Skia) | 14 | rgba-tests.txt |

Each built test executable used `--treenode-filter '/*/*/<filter>/*' --progress off --no-ansi` and a separate temporary results directory. `assembly-hashes.txt` identifies tested binaries. These tests cover managed resources, custom decoration history, supported retained recording and append rollback, plus existing RGBA pixel rendering. They do not test drawing-image playback or native effect execution.

Narrow suppressions retain required canonical legacy obsolete members, parameter names, enumerator metadata, exact decoration value comparison and the WPF overload's CLS attribute. Ordinary diagnostics were fixed. See [image resources](../../image-drawing-resources.md), [drawing groups](../../drawing-groups.md) and [decorations](../../text-decoration-resources.md) for remaining behavior limits. DrawingContext extensibility, arbitrary custom pen rendering, complete imaging/WIC support, macOS/Windows execution and prebuilt WPF binary compatibility remain open. Historical frozen inventory totals and SDK/settings-only migration are unchanged.
