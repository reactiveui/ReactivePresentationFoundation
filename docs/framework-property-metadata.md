# Framework property metadata

Framework metadata describes dependency-property defaults, inheritance, layout invalidation and default binding behavior. Custom RPF controls use the WPF `System.Windows` API. The implementation is independently authored C# based on public declarations and documentation.

## Override the behavior you intend to change

An omitted default or callback retains the closest base metadata value. Changed callbacks compose in base-to-derived order; a supplied coercion callback replaces the inherited coercer.

For example, a custom control can constrain values without turning off inherited context:

```csharp
public class StatusView : UserControl
{
    static StatusView()
    {
        DataContextProperty.OverrideMetadata(
            typeof(StatusView),
            new FrameworkPropertyMetadata
            {
                CoerceValueCallback = static (_, value) => value
            });
    }
}
```

Assign `Inherits = false` explicitly when a property should stop inheriting on the derived type. Omission and an explicit false assignment have different meanings.

The five layout flags, `BindsTwoWayByDefault` and `IsNotDataBindable` retain a true value from base metadata. `Inherits`, `Journal`, `OverridesInheritanceBehavior` and `SubPropertiesDoNotAffectRender` permit an explicit true-to-false override. Metadata becomes immutable after registration or override; create a fresh instance for each operation.

## Constructors and custom metadata

`FrameworkPropertyMetadata` is subclassable and provides the eleven WPF constructor overloads for defaults, callbacks, options, animation prohibition and source-update timing. Derived metadata can override `Merge(PropertyMetadata, DependencyProperty)` and `OnApply(DependencyProperty, Type)`, calling the base implementation to retain framework behavior. The inherited protected `IsSealed` getter reports application state.

`DefaultUpdateSourceTrigger` accepts `PropertyChanged`, `LostFocus` or `Explicit`. `Default` is invalid for metadata: the metadata itself supplies the default. An untouched derived value retains the base trigger; an explicit assignment selects the derived trigger.

`IsDataBindingAllowed` reports false for a read-only property or metadata marked `IsNotDataBindable`. FrameworkElement binding admission rejects those targets before creating the source observer or changing binding attachment state. Read-only registration establishes its identity before invoking metadata application hooks. The rejection uses `ArgumentException`; its precise exception and admission timing have not been compared with native WPF. General dependency-object binding targets remain separate work.

## Compatibility scope

Public declaration checks and ordinary callers compiled against Microsoft Windows desktop reference assemblies establish the selected API contract. They do not execute Microsoft WPF. Detailed constructor option-omission and trigger assignment-tracking rules are cleanroom choices inferred from metadata inheritance; a native WPF comparison remains pending.

The new flag surface does not by itself implement navigation journaling, inheritance barriers or every Freezable render-invalidation rule. Existing RPF layout fallback behavior remains in place. These APIs and the wider control set remain partial until their behavioral and platform gates are complete.

The [validation record](validation/framework-property-metadata/README.md) contains 2,101 passing Linux unit cases, unchanged Microsoft-reference callers, public declaration checks and shared dashboard/native regression receipts. Native Windows and macOS verification remain pending. GitHub Actions credits are exhausted; validation uses local tools.

## Allocation checks

The unchanged C# observer measures 56 bytes for fresh metadata in four constructor shapes and zero bytes for warmed flag/default-value writes, matching the previous version. Fresh metadata plus the new framework Merge override measures 56 bytes; that operation was unavailable in the baseline. Fifty-four existing content, context, lifetime and threading observations also retain their baseline allocation values. These bounded checks establish no native WPF speed comparison or general CPU ranking. See the [measurement project](../benchmarks/FrameworkMetadata.Measurements/README.md) and [allocation evidence](validation/framework-property-metadata/allocations/README.md).

See [content ownership and nonvisual context](content-logical-ownership.md), the [desktop backlog](desktop-compatibility-backlog.md) and the [control ledger](control-compatibility.md).
