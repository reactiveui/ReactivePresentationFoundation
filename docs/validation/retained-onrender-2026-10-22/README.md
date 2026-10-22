# Retained OnRender validation — 22 October 2026

UIElement now records protected OnRender commands transactionally and shares the
completed stream between bounds and paint requests. Invalidation during recording
publishes completed ink while keeping another recording pending; reentrant calls
use the previous completed stream. Hidden-content geometric queries retain prior
ink. Public RenderDrawing overrides remain immediate. See [behavior and resource
invalidation limits](../../retained-onrender.md).

The Linux net10.0 Presentation and Skia test builds pass with zero warnings/errors.
The 136 selected tests pass: 94 Presentation cases across the twelve accompanying
class receipts, and 42 Skia cases across visual bounds/rendering, live video and
viewport retirement. Six new cases verify callback counts, size invalidation,
hidden ink, failed recording recovery, live resource identity, invalidation during
recording and recursive snapshot identity. Build and test receipts accompany this
file; the Skia build receipt is in the [vector delivery](../image-brush-vector-2026-10-22/build.txt).

Product changes are C# and add no public/protected declarations. SDK/settings-only
migration and existing native provider protocols remain unchanged. Lazy recording
is not a complete WPF render dispatcher/compositor; arbitrary visual effects,
automatic resource repaint scheduling and native Windows/macOS comparison remain
open. Historical inventory counts remain unchanged.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/RetainedOnRenderTests/*'
```
