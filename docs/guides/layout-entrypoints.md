# Custom measurement and arrangement

`UIElement.Measure(Size availableSize)` and `UIElement.Arrange(Rect finalRect)` are nonvirtual WPF entrypoints. FrameworkElement inherits them. Applications using the ordinary FrameworkElement override points continue to use `MeasureOverride(Size availableSize)` and `ArrangeOverride(Size finalSize)`; existing WPF source does not need to override the public methods.

For a FrameworkElement subclass:

```csharp
protected override Size MeasureOverride(Size availableSize)
{
    return new Size(120, 40);
}

protected override Size ArrangeOverride(Size finalSize)
{
    return finalSize;
}
```

Earlier RPF versions allowed overriding the public entrypoints. Such overrides are outside the WPF API and now fail compilation; move FrameworkElement content sizing to the protected override points. Keep using Measure and Arrange to request layout, including their canonical named arguments.

Measurement verifies dispatcher access before framework resource preparation. A rejected foreign-thread request cannot install resource subscriptions, initialize the element or run layout/resource callbacks. Invoke layout on the creating dispatcher. This ordering is an explicit RPF thread-boundary policy; native WPF callback timing has not been verified.

Owner-thread measurement still refreshes uncached or changed resource values before retained-size and collapsed gates. A same-rectangle valid arrangement does not independently refresh measurement resources; arrangement of an invalidly measured element invokes the normal measurement path first. Initialization, resource exception identity, reentry and invalidation rules continue through the existing pipeline.

The Linux allocation probe measured zero bytes per warm cached/invalidated Measure or Arrange call before and after this change, with callback counts confirming that invalidated work actually ran. The change adds no instance fields. Timing samples are diagnostics, not a claim of matching native WPF speed. Reproducible C# callers and allocation workloads are in [LayoutFoundation](../../validation/LayoutFoundation/README.md).

This entrypoint correction does not complete the protected Core API migration. Canonical UIElement ArrangeCore(Rect), sealed FrameworkElement Core slots and existing Control-derived protected dispatch differences remain separately tracked; no full layout parity or browser migration is claimed here.
