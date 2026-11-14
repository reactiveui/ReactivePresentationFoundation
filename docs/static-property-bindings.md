# Bindings to static properties

A `Binding` whose path starts with a static property needs no source, as in WPF. The path names the property in parentheses, `{Binding Path=(local:Settings.Title)}`, or passes it as a path parameter:

```csharp
var binding = new Binding { Path = new PropertyPath("(0)", typeof(Settings).GetProperty(nameof(Settings.Title))) };
```

- `Source`, `ElementName`, `RelativeSource` and the data context are ignored for such a path. The path can continue past the static property, for example `(0).Length`.
- The binding can be one-way or two-way, and it works as the binding of a `DataTrigger` and as a setter value.
- The binding follows the changes the declaring type announces. A type may announce them on any thread; each binding is updated on the thread of its target.

## Change notification

RPF listens for changes in one of three ways:

1. What was registered for the type with `RPF.RuntimeTypeRegistry.RegisterStaticPropertyChanged(type, subscribe, unsubscribe)`. This needs no reflection and is the way to use in a trimmed or Native AOT application. This registration is an RPF addition; WPF has no counterpart.
2. A public static event named `StaticPropertyChanged` of type `EventHandler<PropertyChangedEventArgs>` or `PropertyChangedEventHandler`, as in WPF.
3. A public static event of type `EventHandler` named after the property with the suffix `Changed`, as in WPF.

The second and third way use reflection, so they are only available where `RuntimeTypeRegistry.ReflectionFallbackEnabled` is true. A type without any of them is read once.

`SystemParameters` is registered by RPF, so `{Binding Path=(SystemParameters.HighContrast)}` follows the desktop. See [system-parameters-high-contrast.md](system-parameters-high-contrast.md).

## Native AOT

Reading a static property through its `PropertyInfo` uses reflection. `typeof(Settings).GetProperty(nameof(Settings.Title))` keeps the property in a trimmed application; a path written as text needs the type registered with `RuntimeTypeRegistry.RegisterPropertyLookup`. Where a compiled binding can be used instead, it needs neither: see [compiled-bindings.md](compiled-bindings.md).
