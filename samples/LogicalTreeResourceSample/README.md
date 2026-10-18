# Logical tree and document resource sample

This sample keeps one ordinary WPF XAML and C# source tree for Microsoft WPF and Portable RPF. It builds a real `FlowDocument` containing `Section`, `Paragraph`, `Span`, and named `Run` nodes, then proves:

- provider-order `LogicalTreeHelper.GetChildren` traversal, including the `Run` text data child;
- `LogicalTreeHelper.GetParent` and `FindLogicalNode` over current document ownership;
- live `FrameworkContentElement.SetResourceReference` lookup through the RichTextBox formatting owner;
- nearer `FrameworkContentElement.Resources` precedence and replacement;
- collection-backed removal and reparenting into a second document, with stale-root lookup retirement.

Build or run `LogicalTreeResourceSample.csproj` with `-p:RPFBackend=WindowsWpf` for Microsoft WPF on Windows, or `-p:RPFBackend=Portable` for packaged RPF on Windows and Linux. The repository validation wrapper in `validation/LogicalTreeResourceSample/SourceSdk` compiles the exact same files against the current source runtime before the next package cut. Its WSL configuration relocates every build, generator, and intermediate path to `/tmp/rpf-logical-tree`, preventing Windows and Linux generated files from contaminating each other.

The four-host validation matrix and screenshots are recorded in [`docs/validation/logical-tree-resources-2026-10-18`](../../docs/validation/logical-tree-resources-2026-10-18/README.md). It covers native WPF and Portable RPF on Windows, plus Portable RPF through both WSLg X11 and native Wayland selection on Linux. Each host reaches the same initial and full-scenario `PASS` receipts.

The receipt deliberately does not claim WPF document-range generation parity. It snapshots each logical provider once and mutates the tree only after those cursors are retired. COM/OLE, HWND hosting, registry and shell integration remain Windows-only and are not part of this portable document scenario.
