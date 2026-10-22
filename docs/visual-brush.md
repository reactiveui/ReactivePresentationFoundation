# VisualBrush

`System.Windows.Media.VisualBrush` is a sealed `TileBrush` whose content is a `Visual`. The parameterless constructor and `VisualBrush(null)` create empty content. `VisualProperty` defaults to `null`; `AutoLayoutContentProperty` defaults to `true`.

`AutoLayoutContent` retains the requested Boolean value. It does not schedule measurement, arrangement, or detached-content layout.

The typed `Clone()` and `CloneCurrentValue()` methods return mutable, independent brushes. They retain the original `Visual` reference because visuals are not Freezable objects. Inherited Freezable values, including mutable brush transforms, are copied independently. An empty brush can freeze when its inherited values permit freezing. A brush referencing a live visual cannot freeze: `CanFreeze` returns `false` and `Freeze()` throws `InvalidOperationException`.

The protected content-bounds hook returns `Rect.Empty` for null or empty content. Otherwise it reads `VisualTreeHelper.GetDescendantBounds` and offsets the result by the root visual's `Bounds` origin. For a plain `DrawingVisual`, this exposes current retained `ContentBounds`, including its nonzero origin. Bounds are limited to the existing managed visual model; they do not imply complete WPF layout or composition behavior.

Visual-brush renderer integration and native composition are not implemented. Assigning a visual and reading bounds does not establish rendered visual-brush output.

The protected `OnPropertyChanged` override is retained because WPF declares it on this sealed type. Its current base forwarding uses a narrowly scoped SST1181 suppression to preserve that declaration; detached layout remains unimplemented. Other analyzer findings are fixed normally.

The declaration is checked against the local Microsoft.WindowsDesktop.App.Ref 10.0.13 reference. WPF's [versioned VisualBrush source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/VisualBrush.cs) describes the outer-space bounds hook and detached-content layout behavior that inform the implementation and limits above.
