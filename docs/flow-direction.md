# FlowDirection

`FlowDirection.RightToLeft` mirrors layout as in WPF 11.0.0 (`FrameworkElement.cs`: `GetFlowDirectionTransform`, `ShouldApplyMirrorTransform`,
`ApplyMirrorTransform`, `GetLayoutClip`). The code is in `FrameworkElement.FlowDirectionMirror.cs`.

## What works

- An element whose flow direction differs from that of its visual parent gets the mirror matrix `(-1, 0, 0, 1, RenderSize.Width, 0)` as the first part
  of its visual transform (before the layout transform, the render transform and the offset). The transform is refreshed after every arrange, and a change
  of the property arranges the element again. Because the transform is the visual transform, rendering, hit testing, `TransformToAncestor`, `TranslatePoint`
  and `PointToScreen` are mirrored with it; panels need no code of their own (a horizontal `StackPanel`, `DockPanel`, `Canvas`, `Grid`, `Slider`, `ScrollBar`,
  `ProgressBar` lay out left to right in their own space and appear right to left). As in WPF, alignments are not swapped: the mirror does it.
- Layout clips of a mirrored element carry the mirror transform, as `GetLayoutClip` does; the supplemental rectangle clip is not used for such elements.
- Text is not drawn reversed: an element that is mirrored flips every recorded `FormattedText` back about its own box (`UIElement.CopyRecordedCommands`), so
  glyphs stay upright while the run position is mirrored. Text that starts at the left in the element's own space therefore starts at the right on screen.
- Keys: Left and Right swap in `MenuItem` (menu and submenu navigation), `TreeView` (expand and collapse), `Calendar`, `Slider` (horizontal inversion as
  `Slider.IsInverted`), `TextBox`, `PasswordBox` and `RichTextBox` (caret and selection). `GridSplitter`: the keyboard change flips as in
  `KeyboardMoveSplitter`, and the drag distance is converted from root coordinates into the coordinates of the grid, which also corrects mirrored and scaled grids.

## What is not done

- `TextBlock` ignores `TextAlignment` (this is the case before this change as well), so `TextAlignment.Left/Right` do not mean leading and trailing yet, and
  there is no paragraph direction in the text pipeline: `FormattedText` is created with `FlowDirection.LeftToRight`. Bidirectional reordering of mixed runs
  needs the text formatter port and was not attempted. Selection geometry and carets of text boxes follow the mirror only.
- `Popup` placement is still computed from the screen rectangle of the placement target (which is mirrored); WPF's swap of the attach corners when the popup
  and its target flow differently, and the mirroring of the popup root, are not ported. `ToolTip` and `ContextMenu` placement build on `Popup`.
- Not ported: the ScrollBar right to left context menu, `ComboBox`, `ItemsControl` mouse navigation and `DataGrid` key swaps, caret movement by word,
  `TabControl`, `Window` native layout (a right to left `Window` is mirrored as a visual root by the same transform), `FixedPage` and the flow document pages.

Verified on Linux. Not verified on Windows or macOS, not with real bidirectional text, and not compared with WPF pixels.
