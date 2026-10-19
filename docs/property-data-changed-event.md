# Ink property-data changes

> **Status:** Accepted in exact technical commit `b2db6483384eac30e8d79e8c52cb7015302c8922` on parent `dafe6b893291c21af4c6203ed3119b4fa87a66ff`, against WPF 10.0.13 authority.

`System.Windows.Ink.PropertyDataChangedEventArgs` is a passive `PresentationCore` carrier for one custom-property change. Construct it with the property's `Guid`, the new value, and the previous value, then dispatch it through the canonical typed delegate:

```csharp
using System.Windows.Ink;

Guid propertyGuid = Guid.NewGuid();
object previousValue = new();
object newValue = new();
var change = new PropertyDataChangedEventArgs(propertyGuid, newValue, previousValue);

PropertyDataChangedEventHandler handler = (sender, args) =>
    Console.WriteLine($"{args.PropertyGuid}: {args.PreviousValue} -> {args.NewValue}");

handler(this, change);
```

The carrier stores the three constructor inputs directly. `PropertyGuid`, `NewValue`, and `PreviousValue` return the exact supplied values; object values preserve reference identity. The two object parameters and returns retain WPF's nullable-oblivious metadata.

| New value | Previous value | Result |
| --- | --- | --- |
| nonnull | nonnull | accepted |
| nonnull | null | accepted |
| null | nonnull | accepted |
| null | null | throws `ArgumentException` |

The rejected both-null case uses WPF's `CannotBothBeNull` message and has no parameter name. The neutral message is `'newValue' and 'previousValue' cannot both be null.` Satellite resources supply the exact WPF translations for Czech, German, Spanish, French, Italian, Japanese, Korean, Polish, Brazilian Portuguese, Russian, Turkish, Simplified Chinese, and Traditional Chinese.

The [dated validation dossier](validation/property-data-changed-event-2026-10-19/README.md) records exact source/reference/runtime authority, public metadata and nullability, runtime private-field layout and symbolic IL, all 14 diagnostics, strict `net8.0` through `net11.0` builds and tests, complete selected product-source coverage, rejected mutations, genuine-reference/source/package callers, package-byte identity, exact-current composition, and manifest-bound postimages.

Acceptance is limited to this event payload, delegate, and diagnostic resources. RPF supplies no event owner or producer, custom-property store, ink object, routed event, stroke or stylus pipeline, native integration, or Windows execution result.
