# VisualBrush

`System.Windows.Media.VisualBrush` is a sealed `TileBrush` whose content is a `Visual`. The parameterless constructor and `VisualBrush(null)` create empty content. `VisualProperty` defaults to `null`; `AutoLayoutContentProperty` defaults to `true`.

`AutoLayoutContent` defaults to `true`. Assigning a detached `UIElement` as `Visual` queues layout at normal dispatcher priority. The source is measured with an infinite constraint and arranged at its desired size. A successful outermost `UIElement.Arrange` also flushes pending brush layout before the dispatcher is pumped. Completed work does not run again when its queued callback is reached.

Setting `AutoLayoutContent` to `false`, replacing or clearing `Visual`, or shutting down the dispatcher cancels pending work. Reenabling automatic layout schedules the current eligible source. A source with a visual parent or a currently connected presentation root (including a shown `Window` with no visual parent) is left to its presentation layout. Eligibility and source identity are checked before measurement and again before arrangement, so attachment, presentation connection, or replacement prevents stale layout. A disconnected root becomes eligible for a newly requested brush layout even while its deferred `Unloaded` notification is pending. Plain drawing visuals do not require this layout pass.

The typed `Clone()` and `CloneCurrentValue()` methods return mutable, independent brushes. They retain the original `Visual` reference because visuals are not Freezable objects. Inherited Freezable values, including mutable brush transforms, are copied independently. An empty brush can freeze when its inherited values permit freezing. A brush referencing a live visual cannot freeze: `CanFreeze` returns `false` and `Freeze()` throws `InvalidOperationException`.

The protected content-bounds hook returns `Rect.Empty` for null or empty content. It now measures [command ink in geometric outer space](visual-brush-bounds.md), including the root's available clips and offset. Arranged size alone does not contribute ink; opacity does not erase geometry. Transient measurement attaches no retained resource observers. Hidden-content retention, immediate-mode OnRender behavior and complete transform/effect bounds remain documented limitations.

Skia provides [bounded VisualBrush raster playback](visual-brush-rendering.md) through the existing visual traversal. This does not implement WPF native composition or all visual effects. Presentation-root exclusion uses the actual managed host connection state, including an owned host during reentrant `Show`; arbitrary external HWND detection and 3D visual sources are not implemented.

The canonical protected `OnPropertyChanged` override now coordinates pending layout. The former SST1181 suppression is removed because the override performs actual work. Internal completion hooks preserve the existing public API; they do not add the separate WPF `LayoutUpdated` event.

The declaration is checked against the local Microsoft.WindowsDesktop.App.Ref 10.0.13 reference. WPF's [versioned VisualBrush source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/VisualBrush.cs) describes the outer-space bounds hook and detached-content layout behavior that inform the implementation and limits above.
