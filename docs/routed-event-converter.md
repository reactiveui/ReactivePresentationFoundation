# Routed-event conversion

`System.Windows.Markup.RoutedEventConverter` converts a string into an existing registered `RoutedEvent`, using services supplied by a XAML conversion context. It reports conversion from `string` only and reports no conversion-to support.

For a qualified name such as `local:MyControl.Activated`, the converter trims the whole input, asks `IXamlTypeResolver` to resolve the text before the **first** dot, and searches for the remaining case-sensitive event name. It does not separately trim either component or split on the last dot. A missing context, unsupported input or unresolved event produces the inherited conversion failure. Resolver and service exceptions propagate.

When qualified resolution supplies no owner, the converter requests both `IXamlSchemaContextProvider` and `IAmbientProvider`. It queries the ambient `Style.TargetType`; a missing or non-`Type` ambient value falls back to `FrameworkElement`. Both services must exist for that fallback. `Style.TargetType` carries the canonical `[Ambient]` discovery attribute; this addition does not implement a style execution engine.

Before lookup, the converter explicitly initializes the selected owner and then its base classes in derived-to-base traversal order. Name lookup chooses the nearest owner registration, preserving child shadowing and the identity registered through `AddOwner`. For a `DependencyObject` descendant, lookup includes `DependencyObject` and stops there: registrations on `DispatcherObject` or `object` are not inherited through that boundary. Ordinary CLR owner hierarchies continue through `object`. See [registration and additional owners](routed-event-registration.md).

`ConvertTo` first rejects a null value, then a null destination type; otherwise it throws the inherited unsupported-conversion exception. Conversion does not synthesize an event or a new owner registration.

The focused consumer exercises an actual `XamlObjectWriter` with qualified and ambient converter consumers, followed by harness routed-event delivery. It does not establish `EventSetter`, style-engine or the separate markup-receiver feature's acceptance.

The [dated validation record](validation/routed-event-converter-2026-10-17/README.md) retains official-reference metadata, reference-compiled caller execution, changed-code coverage and source provenance. Its frozen .NET 10.0.13 actor passed nine focused tests and both 98% coverage gates (35/35 executable lines, 34/34 branches). Declared public/protected converter metadata is raw-equal to Microsoft.WindowsDesktop.App.Ref 10.0.13, with 175 rejected mutation controls. These are public-contract and product-execution results; genuine Windows WPF runtime behavior was not executed on this Linux host.
