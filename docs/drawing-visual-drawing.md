# DrawingVisual.Drawing

`System.Windows.Media.DrawingVisual.Drawing` is a public, getter-only `DrawingGroup` property. Like the WPF reference contract, its reference nullability is oblivious: an empty visual returns `null`. It delegates to `VisualTreeHelper.GetDrawing(this)`, sharing the existing retained-content conversion and dispatcher access checks.

The property reads the last completed `RenderOpen` transaction. An open replacement context leaves that completed drawing available until close; closing an empty context clears it. Reading the property does not invoke rendering or include descendants.

Each query creates independent drawing nodes and child collections. Editing those nodes or collections does not replace retained visual content, and later completed transactions do not rewrite earlier snapshots. Referenced brushes, pens, geometries, clips, images, players, and clocks retain their resource identities, so resource mutations can affect both snapshots and retained content.

The conversion supports the commands documented by [VisualTreeHelper.GetDrawing](visual-tree-helper-drawing.md). Unsupported retained command conversion remains subject to that helper's limitations.

## Canonical contract

The official [WPF v10.0.13 DrawingVisual source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingVisual.cs) declares `public DrawingGroup Drawing` with only a getter (lines 243–249). That getter delegates to `internal override DrawingGroup GetDrawing()` (lines 222–236), which verifies read access, returns null without retained content, and otherwise constructs a drawing tree. The internal method is not a public API to add to RPF. The corresponding `Microsoft.WindowsDesktop.App.Ref/10.0.13` documentation identifies `P:System.Windows.Media.DrawingVisual.Drawing` in `PresentationCore.xml`.

`DrawingVisualDrawingTests` covers empty and cleared content, visibility of the previous completed transaction while a context is open, independent completed snapshots, independent nodes and collections, shared brush/pen/geometry/clip resources, and cross-thread query rejection.
