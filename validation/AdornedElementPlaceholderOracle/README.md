# Genuine WPF AdornedElementPlaceholder oracle

This standalone TUnit project references genuine WPF only and pins the Windows Desktop runtime to 10.0.13 with roll-forward disabled. It intentionally has isolated build props/targets to avoid importing RPF project references. No analyzers or warnings are suppressed.

Run on Windows:

```powershell
dotnet test --project validation/AdornedElementPlaceholderOracle/AdornedElementPlaceholderOracle.csproj -- --coverage --coverage-output-format cobertura
```

Windows verification on 2026-11-06: 74 tests passed. Linux and macOS cannot run this genuine WPF project. This oracle does not establish RPF implementation parity.

Pinned implementation source: [dotnet/wpf v10.0.13 AdornedElementPlaceholder.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/AdornedElementPlaceholder.cs).

API shape: unsealed public class derived directly from `FrameworkElement`, implementing `IAddChild`, with `[ContentProperty("Child")]`. Public members declared by the type are its parameterless constructor, read-only `UIElement AdornedElement`, and virtual read/write `UIElement Child` with `[DefaultValue(null)]`. There are no declared public static dependency-property fields. Overrides are `VisualChildrenCount`, `GetVisualChild(int)`, `LogicalChildren`, `OnInitialized(EventArgs)`, `MeasureOverride(Size)` and `ArrangeOverride(Size)`.

Behavior observations:

- Empty instances have null child/adorned element and zero visual/logical children.
- Invalid public visual-child traversal throws `ArgumentOutOfRangeException` with parameter `index` and the supplied index as `ActualValue`. Its base message matches pinned WPF `Visual_ArgumentOutOfRange`: `Specified index is out of range or child at index is null. Do not call this method if VisualChildrenCount returns zero, indicating that the Visual has no children.` Empty and populated cases both use that message.
- During deferred initialization, replacing/clearing `Child` updates both visual and logical parentage; assigning the same child is a no-op.
- `IAddChild.AddChild(null)` is a no-op. Invalid values throw `ArgumentException` with parameter `value` before duplicate checks. A second UIElement throws `ArgumentException`, including when it is the same child.
- `IAddChild.AddText` accepts null, empty strings and whitespace; non-whitespace throws `ArgumentException`.
- Standalone initialization throws `InvalidOperationException` but leaves `IsInitialized` true. Assigning a first child outside deferred initialization invokes that check: assignment throws after storing the child and attaching its visual parent, before setting its logical parent. The child remains stored, its visual parent is the placeholder, and its logical parent is null.
- Direct standalone `MeasureOverride` throws `InvalidOperationException` even with no child. Direct empty `ArrangeOverride` returns the supplied bounds.
- In an ordinary control template, initialization succeeds, `AdornedElement` stays null, desired size is zero, and the child is not measured.
- A newly constructed `Border` starts measure-valid. Assigning `Width` invalidates it, whereas attaching a clean child to the placeholder during deferred initialization leaves it valid. Both parsed and `FrameworkElementFactory` control templates preserve this distinction: unsized children stay valid after application and control measurement; sized children stay invalid at both checkpoints. Child invalidity in the sized examples reflects property assignment, not a measure operation by the placeholder.
- Applying a `DataTemplate` through `ContentPresenter` also initializes successfully. The placeholder's `TemplatedParent` is that presenter. `AdornedElement` is null; measuring the presenter produces zero desired size for both presenter and placeholder and leaves the child unmeasured.
- Clearing or replacing that presenter's data template then measuring clears `TemplatedParent` on the retired root, nested placeholder and placeholder child. The root loses its visual parent; internal logical child relationships remain intact.
- Calling `LoadContent()` directly on the parsed data template throws `System.Windows.Markup.XamlParseException`, whose direct inner exception is `InvalidOperationException` with message `Can only use AdornedElementPlaceholder as part of Template.`
- Detached `ControlTemplate.LoadContent()` initializes ordinary roots with null templated/logical parents. Ownerless template bindings for `Border.Width`, `Tag` and `Background` yield their defaults (`NaN`, null, null). A detached placeholder control-template root throws the same parse wrapper and direct initialization exception as a data-template placeholder.
- Parsed control/data templates start unsealed, and detached `LoadContent()` seals both. Assigning `Control.Template` seals immediately. Assigning `ContentPresenter.ContentTemplate` does not seal until `ApplyTemplate()` uses it.
- Factory-backed control/data templates differ: `LoadContent()` on an unsealed factory template throws `InvalidOperationException` and leaves it unsealed. After explicit `Seal()`, detached loading succeeds and returns fresh initialized roots/children without templated parents.
- Explicit data-template root `DataContext` overrides the presenter's item, for both `Border` and placeholder roots; descendants inherit the explicit value. The template attribute has `ParentTemplate` value source and `ReadLocalValue` returns `UnsetValue`. Without it the root inherits the item. A runtime root `DataContext` assignment has `Local` source and overrides both; clearing it restores the template value or inherited item. The presenter retains the item throughout.
- Both factory and deferred data-template root/child `OnInitialized` callbacks already observe the item or explicit root override. Root value source is `Inherited` or `ParentTemplate`; child source is `Inherited`; both local slots are unset. Both elements already have the presenter as templated parent, and visual parenting is already established (root to presenter, child to root) before those callbacks.
- Factory and deferred control templates likewise attach the root to the control and nested child to the root before `OnInitialized`. Both nodes already identify the control as templated parent and inherit its data context with unset local slots. Their visual parents remain the same after application.
- Explicit item collection children and inline UI children initialize with their logical parent already established (`ItemsControl` or `InlineUIContainer`), while their visual parent is null. Both inherit the owner context and identify the applied template owner. The inline container itself initializes with its parent `TextBlock`, owner context and template owner already established.
- A custom writable `FrameworkElement` property receives its child before the child initializes, even when the setter does not adopt it. An adopting setter supplies visual/logical parenting and inherited context before initialization; a nonadopting setter leaves visual parent and context null. Both children already identify the applied template owner.

Logical enumeration snapshots the child at enumerator creation. `Current` is null before enumeration, after exhaustion and after reset. Reset replays the original child even after replacement.

Real validation-adornment tests use an undisplayed native `HwndSource` to connect the visual tree, an `AdornerDecorator`, and public binding/validation APIs. They verify:

- Adding an error creates one adorner. Its placeholder identifies the actual target, and desired size, render size and child render size match the target's render size. Clearing the error removes feedback.
- An alternate site supplies the adorned element, render size and its own error template. Migrating an active error to a site removes feedback from the source; clearing the site restores source feedback and clears the inverse site relationship.
- Changing an active error template replaces adorner identity. A null error template removes feedback while the validation error remains.
- Independent binding errors share one adorner; clearing the first preserves its identity and clearing the last removes it.
- A `ValidationStates` visual-state group suppresses adorner creation.
- A group on an ordinary `Border` child does not suppress feedback on its parent. A group on a `Control` template root does suppress feedback on that control.
- A plain `ContentControl` applies a placeholder data template through its default template's `ContentPresenter`; that presenter becomes the placeholder's templated parent.
- Native WPF retains an adorner if an Added event handler clears the same expression: `HasError` is false afterward. A Removed handler invalidating the same expression leaves `HasError` true but removes feedback. Clearing an error after detaching its target leaves the original adorner in its old layer. These observations pin native behavior rather than suggesting corrected semantics.

These tests establish publicly observable reference/layout behavior; they do not inspect the private `ReferenceElement` field.

Transform observations use template padding `(7,11)`, an ancestor rotation of 90 degrees and placeholder scale `(2,3)`. `GetDesiredTransform` applies the incoming adorned-element transform first and the inverse placeholder-to-adorner transform second. The reversed order produces different coordinates. For an incoming matrix `(2,1,-1,3,40,50)`, point `(3,5)` maps to `(30.5,-52/3)`.

With the adorned target scaled `(2,3)`, rotated 90 degrees, and positioned at `(30,40)`, the real layer maps adorner point `(3,5)` to `(19.5,-26/3)`. Moving the target to `(80,60)` and mutating its scale to `(4,2)` then calling root `UpdateLayout()` updates that mapping to `(32.5,-27)`, without an explicit layer update. Point checks permit `1e-10` floating-point composition error.

A singular external adorner render transform does not affect direct desired-transform composition. After error clearing detaches the cached reference subtree, querying the old adorner's desired transform throws `InvalidOperationException`.

Layer mutation observations: an adorner can remove itself during measure or arrange without throwing. The remaining sibling receives both layout stages after measure removal; native arrange removal skips the shifted sibling's arrange in that update. Removing the adorned visual leaves its adorner available immediately, then root `UpdateLayout()` removes the orphan.

The additional null-formatting probe confirms `TargetNullValue="null"` bypasses `StringFormat="<{0}>"` for both CLR null and `DBNull.Value`.

The reference-size comparison uses floating-point tolerance. A counting placeholder with target desired width 80 and render width `double.BitIncrement(80)` is not remeasured after invalidating its template owner and adorner; render width 81 causes one additional measure override invocation. Both cases assert the target is measure-valid and the reference desired size equals the render width. Invalidating only the adorner leaves its child control's measure cache intact, so the fixture also invalidates that owner to expose the conditional reference invalidation.
