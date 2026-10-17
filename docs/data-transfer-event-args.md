# Data-transfer event arguments

`System.Windows.Data.DataTransferEventArgs` is a public, unsealed `RoutedEventArgs` subclass in PresentationFramework. Its only constructor is internal and takes `DependencyObject targetObject` and `DependencyProperty dp`. Applications cannot construct it through a public constructor.

`TargetObject` and `Property` have public getters and no setters. The constructor stores both supplied references unchanged, including null. These values remain independent of the inherited mutable routed-event state. Construction leaves `RoutedEvent`, `Source`, and `OriginalSource` null and `Handled` false.

The protected `InvokeEventHandler(Delegate genericHandler, object genericTarget)` override casts the supplied delegate to `EventHandler<DataTransferEventArgs>` and invokes it with `genericTarget` as sender and the current arguments instance. It preserves sender and argument identity, including a null sender. Ordinary multicast ordering and exception propagation apply: an exception stops later handlers and propagates unchanged. A null delegate reaches invocation and throws `NullReferenceException`; an incompatible delegate type throws `InvalidCastException` at the cast.

```csharp
using System;
using System.Windows.Data;

EventHandler<DataTransferEventArgs> handler = (sender, args) =>
{
    var bindingTarget = args.TargetObject;
    var bindingProperty = args.Property;
};
```

This example declares a handler only. The [validation record](../validation/DataTransferEventArgsParityV1435/README.md) reports raw public/protected metadata equality against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 (126 mutation controls rejected), a genuine-reference caller pass, and three focused cases passing. Focused coverage was 9/9 executable lines (100%); no branches were measured. Dispatch is exercised through a custom direct routed event.

This scope covers the event-data primitive and its typed routed-event dispatch. It does not establish a binding transfer engine, automatic source/target transfer notifications, `Binding.SourceUpdated` or `Binding.TargetUpdated` integration, full WPF parity, other target frameworks, or Windows-runtime replay.
