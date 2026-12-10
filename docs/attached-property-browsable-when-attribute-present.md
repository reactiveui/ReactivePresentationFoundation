# Attribute-gated attached-property browsing

> **Status:** `System.Windows.AttachedPropertyBrowsableWhenAttributePresentAttribute` is a bounded accepted WindowsBase contract. Its declaration, value semantics, internal predicate, four-target delivery, and package presence are verified within the scope below.

Use `AttachedPropertyBrowsableWhenAttributePresentAttribute` on an attached-property accessor when a property browser should offer that property only for targets carrying a particular nondefault attribute.

```csharp
using System;
using System.Windows;

[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class SupportsMeteringAttribute(bool enabled) : Attribute
{
    public bool Enabled { get; } = enabled;

    public override bool IsDefaultAttribute() => !Enabled;
}

public static class Metering
{
    public static readonly DependencyProperty SampleRateProperty =
        DependencyProperty.RegisterAttached(
            "SampleRate",
            typeof(int),
            typeof(Metering));

    [AttachedPropertyBrowsableWhenAttributePresent(typeof(SupportsMeteringAttribute))]
    public static int GetSampleRate(DependencyObject target) =>
        (int)target.GetValue(SampleRateProperty);

    public static void SetSampleRate(DependencyObject target, int value) =>
        target.SetValue(SampleRateProperty, value);
}

[SupportsMetering(enabled: true)]
public sealed class MeteredElement : DependencyObject;
```

The attribute can be applied once to a method and is inherited. Its constructor retains the exact nonnull `Type` supplied by the caller; `AttributeType` returns that same `Type`. Two instances compare equal and have equal hash codes when their stored types are equal. The class inherits the ordinary attribute `TypeId`, so separate instances share the class type as their identity.

## Browsability rule

The internal predicate validates the target object before the dependency property. It then evaluates the target through `TypeDescriptor.GetAttributes(target)[AttributeType]`.

| Target attribute state | Predicate result |
| --- | --- |
| Attribute absent | `false` |
| Attribute present and `IsDefaultAttribute()` returns `true` | `false` |
| Attribute present and `IsDefaultAttribute()` returns `false` | `true` |

Inherited class attributes participate according to their own `AttributeUsage`. Instance-specific providers registered through `TypeDescriptor.AddAttributes` also participate, and removing such a provider removes its effect. The dependency-property argument is null-checked but does not otherwise change this attribute-presence decision.

The constructor accepts any nonnull `Type`; callers should supply an `Attribute` type for meaningful property-browser use. A null constructor argument throws `ArgumentNullException` with `ParamName` `attributeType`. Null predicate arguments throw in `d`, then `dp`, order.

## Delivery and scope

The type is owned by the strong-named `WindowsBase` assembly and ships in `RPF.WindowsBase.Canonical` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Applications using the portable stack should normally select the complete graph through `ReactiveUI.RPF.Sdk` and keep all RPF package versions aligned.

The accepted implementation provides the public attribute contract and its internal direct predicate. The current repository has no production call site that composes this predicate into `DependencyPropertyDescriptor`, an attached-property enumeration service, a designer, or an IDE property grid. The validation invokes the real internal predicate directly and through source/package consumers; it does not establish end-to-end property-browser discovery, editor UI behavior, Windows designer behavior, or whole-WPF parity.

The [validation dossier](validation/attached-property-browsable-when-attribute-present-2026-10-19/README.md) records exact WPF 10.0.13 authority, technical bytes, builds, tests, coverage, metadata, callers, package assets, replay, and claim boundaries.
