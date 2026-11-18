# Decorator and custom XAML content

`System.Windows.Controls.Decorator` owns one child in the logical and visual trees. `Border` derives from it, preserving WPF's inheritance chain. The shared examples keep their C# and XAML declarations when selecting the RPF SDK.

## Derive a control

Override `MeasureOverride` and `ArrangeOverride` to customize layout. `Child` is virtual, so a derived control can observe assignments while delegating ownership to the base property:

```csharp
public sealed class SingleCard : Decorator
{
    public override UIElement Child
    {
        get => base.Child;
        set => base.Child = value;
    }
}
```

The public child declaration supports ordinary WPF overrides in projects that enable nullable warnings and treat warnings as errors. A null child represents empty content. The default layout measures the child within the available constraint and arranges it to fill the allocated space.

```xml
<local:SingleCard>
  <TextBlock Text="A reusable WPF control" />
</local:SingleCard>
```

See the [shared example](../validation/DecoratorContent/Fixture) for implicit content, explicit child properties and a custom `IAddChild` implementation. Its code and XAML are shared with the Microsoft WPF build.

## Ownership and threading

Child mutations belong to the creating dispatcher. RPF validates ownership and cycles before removing the existing child. Replacing content commits the child slot and both parent relationships before notifying application code. A callback can replace or reparent content again; the newer operation remains authoritative. Independent cleanup and layout phases preserve the first exception if a callback fails.

A child already owned logically by the same decorator can acquire visual ownership. A child with a foreign logical or visual owner is rejected. Plain `UIElement` content receives visual ownership without a fabricated `FrameworkElement.Parent` property. Clearing or replacing a child invalidates measurement, including a bare child or a derived owner that omits a base visual-change notification.

## Portable XAML

The portable compiler supports custom CLR content through `IAddChild`. It delivers child objects and significant text in XML node order; retained CDATA also reaches the interface. `Decorator` accepts whitespace, rejects significant text and admits one `UIElement`.

Explicit `Decorator.Child`, `Border.Child` and supported custom child property elements assign the real virtual property. Canonical inherited child owners on custom subclasses are checked by ordinary C# compilation. This route does not load user assemblies during XAML compilation or provide a general reflection-based content-property engine.

## Border layout

`Border.MeasureOverride` accounts for every side of `Padding` and `BorderThickness`. `ArrangeOverride` places the child within that area. Derived canonical arrangement results pass through the existing framework size and alignment logic. Earlier RPF subclasses that override `MeasureCore` or `ArrangeCore` retain their compatibility bridges.

Rendering supports uniform corner radii; nonuniform radii remain a separate compatibility task. Complete numeric validation, automation, localization behavior, templates and native WPF pixel equivalence remain pending. The canonical [`OnVisualParentChanged(DependencyObject oldParent)` override](visual-parent-notifications.md) is available alongside the older RPF parameterless hook.

## Validation

Local Linux x64 validation on .NET 10.0.12 passes 1,332 framework tests, 321 SDK tests and nine unchanged-caller checks. These include real generated consumers, nullable-enabled WPF overrides, older RPF binaries and bounded object-lifetime observations. The [validation record](validation/decorator-content/README.md) contains the exact scope and receipts.

The shared sample and dashboard controls compile against Microsoft WPF reference 10.0.13, including Page/BAML generation. Portable execution verifies real parent relationships, mixed-content order and an inherited dashboard binding edit, with one owner-thread notification and 934 changed pixels in the focused capture. A separate instrumented generated sample opens a real Linux Rust window, renders, closes once, unloads and finishes dispatcher shutdown on its owner thread.

The same frozen allocation observer measures eight common workloads before and after this change. Construction remains 1,744 bytes for FrameworkElement and 1,752 for Border; warmed add/clear, replacement, context-write pairs and cached layout remain zero bytes; invalidated layout remains 72 bytes per operation. New Decorator construction measures 1,752 bytes. These bounded managed measurements establish no allocation regression in those workloads; they do not establish a CPU speedup or native WPF performance parity. See the [C# benchmark](../benchmarks/DecoratorContent.Measurements/README.md).

Native Windows and macOS execution remain unverified. The Windows build evidence does not establish native runtime behavior. macOS remains an intended target for later verification when a suitable runner is available; GitHub Actions credits are exhausted.
