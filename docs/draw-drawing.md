# DrawingContext.DrawDrawing

`DrawDrawing(Drawing drawing)` records the actual live resource identity in local drawing coordinates. It does not wrap the resource in a DrawingImage or scale it to its bounds. Null adds no command. A closed context throws before considering a null argument, matching the official WPF v10.0.13 generated RenderDataDrawingContext implementation.

Recording into a DrawingGroup and converting retained commands for VisualTreeHelper.GetDrawing preserve the supplied Drawing object. Nested geometry, brush, image, group, transform, and player changes propagate through the Freezable graph. DrawingVisual observes the root weakly, updates bounds and invalidates its content; replacing a recording detaches the previous subscriptions. Publication stages observers under the existing rollback cleanup. Failed DrawingGroup recording releases its open-context ownership so it can be reopened.

DrawingVisual publication validates access and limits active group/vector-image resource paths to 128 drawings, rejecting cycles while allowing shared acyclic children. Direct GeometryDrawing ink uses geometry fill/stroke hit testing; composite drawing ink currently uses its enclosing bounds, as do image commands.

The Skia renderer dispatches direct resources through its existing Drawing walker. GeometryDrawing, ImageDrawing, VideoDrawing, and DrawingGroup support includes group transforms, clips, and opacity. Masks, nonempty guidelines, legacy bitmap effects, and unsupported drawing types throw explicitly. Canvas save state is restored on rendering failure.

API scope: upstream DrawingContext is abstract with an abstract DrawDrawing member. This repository already exposes a concrete DrawingContext with concrete drawing members and a public constructor. This addition follows that existing structure; it does not claim to resolve that broader API inheritance difference.

Reference: [WPF v10.0.13 RenderDataDrawingContext generated implementation](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/RenderDataDrawingContext.cs).
