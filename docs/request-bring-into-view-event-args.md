# Request-bring-into-view event arguments

`System.Windows.RequestBringIntoViewEventArgs` is a public, unsealed `RoutedEventArgs` subclass in PresentationFramework, paired with `RequestBringIntoViewEventHandler(object sender, RequestBringIntoViewEventArgs e)`. Its only constructor is internal: `RequestBringIntoViewEventArgs(DependencyObject target, Rect targetRect)`. Applications cannot construct it through a public constructor.

`TargetObject` and `TargetRect` have public getters and no setters. The constructor stores the supplied target reference and rectangle unchanged, including a null target, `Rect.Empty`, negative coordinates, and rectangles containing NaN or infinite components. It performs no additional validation or normalization. These values remain independent of the inherited mutable routed-event state. Construction leaves `RoutedEvent`, `Source`, and `OriginalSource` null and `Handled` false.

The protected `InvokeEventHandler(Delegate genericHandler, object genericTarget)` override casts the supplied delegate to `RequestBringIntoViewEventHandler` and invokes it with `genericTarget` as sender and the current arguments instance. It preserves sender and argument identity, including a null sender. Ordinary multicast ordering and exception propagation apply: an exception stops later handlers and propagates unchanged. A null delegate throws `NullReferenceException` at invocation; an incompatible delegate type throws `InvalidCastException` at the cast.

```csharp
using System.Windows;

RequestBringIntoViewEventHandler handler = (sender, args) =>
{
    DependencyObject target = args.TargetObject;
    Rect region = args.TargetRect;
};
```

This example declares a handler only. The [validation harness](../validation/RequestBringIntoViewEventArgsParityV1456/README.md) exercises construction, protected dispatch, and dispatch through a custom direct routed event with a caller compiled against genuine WindowsDesktop reference assemblies. Accepted .NET 10 verification recorded 3/3 focused tests passing, a passing official-reference-compiled caller on the physical candidate closure, raw public/protected metadata equality, and whole-file coverage of 9/9 executable lines and 0/0 branches. Execution used .NET 10.0.13. See the [accepted evidence dossier](validation/generator-routed-contracts-2026-10-17/README.md).

This scope covers the event-data primitive, its delegate, and typed routed-event dispatch. It does not establish scrolling, a bring-into-view engine, automatic request production, framework `RequestBringIntoView` event integration, full WPF parity, other target frameworks, or Windows-runtime replay.
