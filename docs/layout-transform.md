# LayoutTransform

`FrameworkElement.LayoutTransform` takes part in layout as in WPF 11.0.0. The measure, arrange and clip passes are ported from
`FrameworkElement.cs` (`MeasureCore`, `ArrangeCore`, `GetLayoutClip`, `SetLayoutOffset`, `FindMaximalAreaLocalSpaceRect`).

## How it works

- Measure (`FrameworkElement.LayoutTransform.cs`, `MeasureTransformedLayout`): the transform is snapshotted (WPF's `LayoutTransformData`), so an animated
  transform cannot make measure and arrange disagree. The content is measured at the largest local rectangle whose transformed bounding box fits the
  available size (`LayoutTransformMath.FindMaximalAreaLocalSpaceRect`); the desired size is the margin plus the bounding box of the transformed desired
  size, limited by the minimum, the maximum and the available size.
- Arrange (`ArrangeTransformedLayout`, `ArrangeTransformedContent`): the content is arranged at its untransformed size (or the largest local rectangle that
  fills the slot when the alignment stretches). The alignments and the margin work on the bounding box of the transformed render size. The element's
  bounds origin is the aligned bounding box, and the visual transform contains the layout transform followed by a shift by the negated bounding box
  origin, so that the transformed content starts at the bounds origin.
- Visual transform (`UIElement.UpdateRenderTransform`, called after every arrange): layout transform, then `RenderTransform` about `RenderTransformOrigin`
  (scaled by the render size at that time), then the visual offset. Rendering, hit testing, `TransformToAncestor` and `TranslatePoint` read this one
  transform. With no layout transform, no mirroring and the identity `RenderTransform` no transform is allocated.
- Clip (`CreateTransformedLayoutClip`): the slot clip is computed in the bounding box space and carries the inverse of the layout transform into the local
  space, intersected with the clip by the maximum size, as in `GetLayoutClip`.
- Layout rounding: the margins, the minimum and maximum, the sizes and the offset round exactly where WPF rounds them; the unrounded transformed desired
  size is kept for the arrange pass (`TransformedUnroundedDS`).
- A change to the property, or to the transform's own properties (rotation angle, scale), invalidates the measure.

## Viewbox

`Viewbox` no longer sets `LayoutTransform` on its child (that never scaled anything). It follows `ViewBox.cs`: `ComputeScaleFactor`, the size of the
scaled child as its size, and `Stretch` and `StretchDirection` affect measure. Where WPF scales a `ContainerVisual` that holds the child, RPF scales the
child and its offset with an internal parent-content scale (`FrameworkElement.SetParentContentScale`), because RPF's layout does not support a plain
visual between a framework element and its child.

## Document viewers

`DocumentViewer`, `FlowDocumentPageViewer` and `FlowDocumentScrollViewer` set `LayoutTransform` for the zoom; the zoom now changes the layout size.

## Deviations from WPF

- `FrameworkElement.LayoutTransform` keeps a field for the snapshot instead of an `UncommonField`.
- The `FrameworkAppContextSwitches.DoNotApplyLayoutRoundingToMarginsAndBorderThickness` switch is not ported (see layout-rounding.md).
- The arrange keeps the smaller of the local arrange size and the effective maximum with one comparison; WPF assigns the maximum only when it is smaller by
  more than the tolerance. The difference is below the layout tolerance.

Verified on Linux. Not verified on Windows or macOS, and not compared with WPF pixels.
