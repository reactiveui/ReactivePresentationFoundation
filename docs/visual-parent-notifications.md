# Visual parent notifications

`Visual` exposes the WPF `OnVisualParentChanged(DependencyObject oldParent)` virtual method, and `FrameworkElement` declares its override. Custom controls can keep the ordinary WPF override when switching SDKs:

```csharp
using System.Windows;
using System.Windows.Controls;

public sealed class ParentAwareCard : Decorator
{
    public DependencyObject? PreviousParent { get; private set; }

    protected override void OnVisualParentChanged(DependencyObject oldParent)
    {
        PreviousParent = oldParent;
        base.OnVisualParentChanged(oldParent);
    }
}
```

The method has WPF's protected internal declaration; a subclass in another assembly uses `protected override`. Its parameter preserves the reference API's oblivious nullable contract. `oldParent` can be null at runtime for attachment.

## Ownership and callbacks

The argument captures the previous physical parent for that transition. Removing a child reports its former visual owner; attaching an unparented child reports null. Moving between owners produces removal and attachment notifications. Logical ownership is a separate relationship.

The physical tree is committed before the callback. Decorator also commits its child slot and logical relationship before delivering its notifications. Reentrant callbacks can change ownership again; revision checks prevent obsolete transitions from publishing later framework work. Call the base implementation to preserve framework notifications.

## Existing RPF subclasses

The earlier parameterless `OnVisualParentChanged()` hook remains an additive RPF API. The canonical default implementation calls that virtual hook, preserving existing source and binary overrides. FrameworkElement bridges through the canonical base method; the existing parameterless implementation continues to perform its framework phases.

Notification dispatch enters the canonical method once. It does not independently invoke both overloads. Existing scoped joint-notification guards, nested ordinary notifications, first-exception handling and frame cleanup remain in use. The bridge adds no field to each visual.

## Validation

Local Linux x64/.NET 10 checks pass 1,343 framework tests, including 11 new hook cases, plus 321 SDK, 159 Skia and 10 compatibility cases. Three unchanged Microsoft-reference probes now receive their expected callbacks. Nine earlier unchanged callers, including old RPF binaries and bounded weak-release checks, also pass with the new dispatch.

The same allocation observer records unchanged construction and warmed-operation counts. Shared application captures are unchanged, and the instrumented generated sample completes real Linux startup, close, unload and dispatcher shutdown. See the [validation record](validation/visual-parent-hook/README.md) for exact inputs and limits. Native Windows and macOS execution remain unverified.
