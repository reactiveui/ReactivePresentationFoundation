# VisualTreeHelper.GetDrawing

`System.Windows.Media.VisualTreeHelper.GetDrawing(Visual reference)` returns a mutable `DrawingGroup`, or `null` when the visual has no retained local drawing. A null argument throws `ArgumentNullException` with parameter name `reference`; the query verifies the visual's dispatcher access.

The query reads the last completed recording from `DrawingVisual.RenderOpen` or `UIElement.OnRender`. It does not invoke `RenderDrawing` overrides, run `OnRender`, update layout, or include descendants. Invalidating an element leaves the previous completed recording available until the next render publishes replacement content. Hidden elements can therefore still expose previously recorded content. Visual placement, opacity and layout clipping are not folded into this local drawing; clips recorded inside the drawing context are preserved.

Each call creates new enclosing nodes and child collections. Editing those new nodes or collections does not replace retained commands. Explicit DrawDrawing commands retain the supplied Drawing object directly, so edits to it remain live. Referenced brushes, pens, geometries, image sources, video players and animation clocks also retain their identities.

The managed conversion currently supports rectangles, rounded rectangles, explicit geometry/drawing resources, images, videos and nested drawing-context clips. Text and RPF visual/viewport extension commands still throw `NotSupportedException` during conversion. This is a remaining limitation, not a WPF behavior claim.

## Canonical reference

The implementation follows the official WPF `v10.0.13` sources: [VisualTreeHelper.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/VisualTreeHelper.cs), [Visual.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Visual.cs), [DrawingVisual.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingVisual.cs), [UIElement.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs), and [DrawingServices.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingServices.cs). The helper delegates to the visual's retained-content query; the base visual returns null, and the drawing-bearing implementations convert existing render data through a new drawing context.
