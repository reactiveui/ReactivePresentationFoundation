# Layout rounding

`UseLayoutRounding` snaps the layout of an element to device pixels, as in WPF 11.0.0. The helpers live in
`UIElement.LayoutRounding.cs` (`RoundLayoutValue`, `RoundLayoutSize`, `RoundLayoutRect`, `GetDpi`, ported from `UIElement.cs`);
`LayoutRounder` bundles them with the DPI scale of an element and returns its input unchanged when the property is off, so the
unrounded layout path is untouched.

The DPI scale comes from `VisualTreeHelper.GetDpi`, the scale of the root of the visual tree (`VisualTreeHelper.SetRootDpi`). A value is
rounded to a multiple of `1 / scale`; at scale 1 `Math.Round` is used, which rounds half pixels to the even pixel as in WPF.

## What is rounded

- `UIElement.Arrange`: the slot the parent allocates (`RoundLayoutRect`), before the element arranges.
- `FrameworkElement` measure (`MeasureRoundedLayout`, from `FrameworkElement.MeasureCore`): the margins as one value per axis,
  the minimum, maximum and explicit sizes, the size handed to `MeasureOverride`, and the desired size. After a measure that clipped
  nothing the arrange derives the unclipped desired size from the rounded desired size minus the rounded margins, as WPF does.
- `FrameworkElement` arrange (`ResolveConstrainedArrangeRect`, `ArrangeCore`): the margins, the minimum and maximum, the size handed to
  `ArrangeOverride`, the render size, the client size and the final offset.
- `FrameworkElement` layout clip (`GetLayoutClip`): the maximum and the clip rectangles.
- `LayoutTransform` branches (`FrameworkElement.LayoutTransform.cs`): the margins, the minimum and maximum, the available size, the transformed desired size,
  the unrounded transformed desired size the arrange pass compares against, the render size, the bounding box and the offset (see layout-transform.md).
- `Grid`: the sizes of the definitions (`Grid.Arrange.cs`, phase 5 of the arrange), using the shared `UIElement.RoundLayoutValue`.
- `Border`: the border thickness in measure and arrange, and the pen thickness in `OnRender`.
- `GridSplitter`: the accumulated drag distance, rounded to a device pixel on the axis being resized.
- `VirtualizingStackPanel`: `ExtentWidth` and `ExtentHeight`.
- `TextBox` and `RichTextBox` (`TextBoxBase`): `ExtentWidth` and `ExtentHeight`, as `TextBoxView` rounds its extent.
- `TextBlock`: the offset of embedded `InlineUIContainer` content.

## SnapsToDevicePixels

`SnapsToDevicePixels` publishes the pixel snapping guidelines of WPF: when the element snaps and has drawn something, `VisualXSnappingGuidelines`
holds `0` and the render width and `VisualYSnappingGuidelines` holds `0` and the render height (`UIElement.PixelSnapping.cs`, from
`updatePixelSnappingGuidelines`). Changing the property arranges a measured element again. The guidelines are recorded when the element
records its drawing.

## What does not work

- The renderer (`RPF.Wpf.Skia`) does not read `VisualXSnappingGuidelines` or `VisualYSnappingGuidelines`, so snapping has no effect on the pixels
  that are drawn. WPF's `GuidelineSet` support in the renderer does not exist either (see the guideline set handling in `SkiaVisualRenderer`).
- `Border` rounds the thickness of the sides in measure, arrange and the geometry path; the uniform case draws one rounded rectangle (see border-rendering.md).
- `VirtualizingStackPanel` is not WPF's anchoring implementation. The rounding of the anchor offsets and of the average container size has
  no counterpart and is not ported, and neither is the trace output.
- `GridSplitter` rounds the accumulated distance of a drag, not each change, because the RPF resize keeps a baseline-relative distance.
- The `FrameworkAppContextSwitches.DoNotApplyLayoutRoundingToMarginsAndBorderThickness` switch is not ported; margins, minimums, maximums and
  border thickness always round.
- `ScrollContentPresenter` has no layout rounding of its own in the upstream sources except the special case in `MeasureCore` that rounds margins
  even with the switch above, which does not apply.

Verified on Linux. Not verified on Windows or macOS.
