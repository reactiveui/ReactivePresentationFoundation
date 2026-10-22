# Symbol pointers and effect resolution — 22 October 2026

The scoped metadata comparison against Microsoft.WindowsDesktop.App.Ref 10.0.13 finds no missing or extra accessible declarations for `ContentPosition`, `TextPointer`, `TextPointerContext`, `LogicalDirection`, `TextEffectResolver`, or `TextEffectTarget`. `api-surface.json` records the result; `types.txt` defines the scope. This compares declared public/protected members, bases, interfaces, parameter names/defaults and method/property shape. It excludes assembly identity, recursive nullable annotations, most custom attributes and runtime behavior. The separate extensibility audit found no member-contract, restrictive-sealing or missing protected-hook findings for these selected classes.

`SurfaceAudit.cs` and its project reproduce the metadata comparison. Supply the .NET reference directory, a newline-separated list of candidate assembly paths, the WPF reference assembly paths, and `types.txt`, in that order. No WPF assembly is executed on Linux.

Validation ran on this Linux x64 machine using SDK 11.0.100-rc.2.26504.105 and target net10.0. `dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore -v:q` succeeded with zero warnings and errors (`build.txt`). No new analyzer suppressions were required.

All 156 selected tests passed, without skips:

| Filter | Passed | Receipt |
| --- | ---: | --- |
| TextPointer*Tests | 27 | pointer-tests.txt |
| Rich*Tests | 114 | rich-tests.txt |
| FlowDocumentTests | 9 | flow-tests.txt |
| TextSelection*Tests | 3 | selection-tests.txt |
| TextEffectResolverTests | 3 | effect-tests.txt |

Each filter ran with the built presentation test executable's `--treenode-filter '/*/*/<filter>/*' --progress off --no-ansi` options and a separate temporary results directory. `assembly-hashes.txt` identifies the tested binaries. Tests cover supported symbol traversal, live edits/gravity, run splits, layout fallback and arranged geometry, resolver cloning/ranges and identity-based enable/disable, plus existing editor/codec/selection behavior. This was a focused run, not the entire repository test suite or a Windows/macOS runtime run.

See [symbol pointer behavior and limits](../../symbol-text-pointers.md) for detached text containers, Unicode caret/shaping, forced layout revalidation and arbitrary tree-edit limitations. Public declaration equivalence does not establish complete WPF runtime or prebuilt-library compatibility.
