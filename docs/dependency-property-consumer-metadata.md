# Dependency-property metadata consumers

Three repairs restore formatting inheritance, content DataContext inheritance and ToolTip's default binding mode after ordinary registration began separating original-owner metadata from property-wide defaults. Actual-DLL validation and source-bound results are retained in the [dated evidence record](validation/dependency-property-consumer-metadata-2026-10-18/README.md).

## Formatting through a content tree

`TextElement.FontFamily`, `FontSize`, `FontWeight`, `FontStyle`, `FontStretch` and `Foreground` use `RegisterAttached` in RPF. Their framework metadata therefore remains property-wide, allowing inherited formatting to pass through unrelated framework owners such as panels and reach Control and TextBlock owners.

For example, formatting on a ContentControl can propagate through its StackPanel content to a Control or TextBlock. A local value overrides the inherited value; clearing that local value restores inheritance. The five font properties retain their measure/render flags. Foreground retains its render-only behavior: changing it invalidates presentation without invalidating an already valid measure or arrange.

This is global attached metadata, not copying an ordinary owner's metadata into each added owner. Ordinary `Register` still keeps its supplied framework flags, callbacks and coercer on its original owner's metadata. `AddOwner` without explicit metadata creates an alias and resolves metadata through the actual CLR base chain; an unrelated owner falls back to the property's global default.

## Content DataContext

`FrameworkContentElement.DataContextProperty` continues to alias FrameworkElement's property. RPF supplies fresh owner metadata with `Inherits`, allowing content such as a Span containing a Run to inherit DataContext through ContentControl ownership. Later context changes propagate, and clearing a local context restores inheritance.

The inherited flag belongs to FrameworkContentElement's owner metadata. The ordinary FrameworkElement registration does not make that flag global. RPF's existing effective-value commit path publishes content DataContext events; RPF does not add the upstream callback to that path.

## ToolTip bindings

`ToolTip.IsOpenProperty` continues to alias `Popup.IsOpenProperty`. Fresh ToolTip owner metadata supplies the false default and `BindsTwoWayByDefault`, so a Binding using its default mode can update its source. An explicitly OneWay binding continues to leave its source unchanged.

The focused scenarios invoke real `BindingExpression.UpdateSource` while the target remains closed. They do not exercise native popup dismissal. Canonical WPF independently registers ToolTip.IsOpen; retaining RPF's existing Popup alias restores the intended metadata without claiming WPF property-identity parity.

## Added-owner integration

Control explicitly supplies `Inherits` owner metadata for FontFamily, FontSize, FontWeight, FontStyle, FontStretch and Foreground. The attached TextElement metadata continues to supply the merged measure/render flags and existing defaults; this does not establish WPF system-font or system-brush default parity. The five fonts retain measure/render behavior, and Foreground remains render-only.

FrameworkContentElement.Name continues to share FrameworkElement's Name property and supplies fresh owner metadata with an empty-string default. Its `IsAnimationProhibited` flag is false, including for Run. This follows pinned WPF v10.0.13 source: fresh content-owner metadata does not request that flag, and metadata merging does not copy it from FrameworkElement's original owner. FrameworkElement's own explicit true flag remains unchanged. Correcting this readable metadata value does not enable animation or add an animation API to content elements.

The [added-owner integration record](validation/dependency-property-added-owner-integration-2026-10-18/README.md) records the final source and fresh validation separately. The earlier consumer archive below remains frozen evidence for its earlier source snapshot; its counts and coverage totals do not validate these later additions. The Name conclusion is source-derived, not a Windows WPF execution result or a claim of full WPF API parity.

## Original repair scope and evidence

The original archived repair changed only the three producer/owner files described before the added-owner integration section. Control Background, BorderBrush and BorderThickness were investigated and excluded: the missing flags predate this integration. No new failure was established for Control or TextBlock FontSize fallback reads of `DefaultMetadata`.

The original cohort contains eleven behavior cases: one content-context case, six formatting identities, two render-only Foreground cases and two binding-mode cases. A separate physical actor-closure guard accompanies plain execution. The final fixture includes deterministic text measurement and one FontSize validation case: thirteen plain cases (twelve behavior and one closure guard), twelve covered behavior cases, and one restored closure case passed.

These checks do not establish a whole-suite pass, Windows WPF runtime parity, native ToolTip dismissal or complete binding/layout-system compatibility. See [callback ownership](dependency-property-callback-ownership.md) for the underlying registration and merge contract.
