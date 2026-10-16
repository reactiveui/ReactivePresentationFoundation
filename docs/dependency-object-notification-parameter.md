# Dependency property notification overrides

RPF uses WPF's canonical `e` parameter name for `DependencyObject.OnPropertyChanged` and its overrides. Existing WPF source can call the protected hook with a named argument:

```csharp
protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
{
    base.OnPropertyChanged(e: e);
}
```

This change preserves the method signatures, virtual slots, nullable contracts, fields and execution bodies. Existing compiled callers continue to work. Source written specifically against the former RPF parameter name must change `OnPropertyChanged(args: change)` to `OnPropertyChanged(e: change)`; ordinary WPF callers need no adjustment.

The change covers the base classes, framework overrides, generated templates and example/test subclasses. Verification passed 330 WindowsBase, 1,541 PresentationFramework, 159 Skia and 15 affected SDK tests on Linux. Windows and macOS native behavior remains unverified in this environment.

See the [source compatibility fixture](../validation/DependencyObjectNotificationParameter/README.md) and [validation record](validation/dependency-object-notification-parameter/README.md) for the exact scope and evidence. This bounded repair does not certify full WPF parity.
