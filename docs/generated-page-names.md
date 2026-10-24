# Names in generated pages

The portable compiler registers named page objects in their FrameworkElement root's scope during `InitializeComponent`. Code can use the generated field or `FindName` immediately afterward, including for content that belongs to a templated control but has not yet acquired a visual parent.

```xml
<UserControl x:Class="Example.StatusView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Name="StatusRoot">
    <TextBlock x:Name="StatusText" Text="Ready"/>
</UserControl>
```

```csharp
public partial class StatusView : UserControl
{
    public StatusView()
    {
        InitializeComponent();
        var text = (TextBlock)FindName("StatusText");
    }
}
```

Registration follows the generated field and Name assignment. It precedes the object's generated EndInit and later deferred work. This is RPF's generated order; exact native WPF initialization callback timing remains unverified.

Literal `Name="StatusText"` supplies the same field and registration as `x:Name="StatusText"`. Compiled XAML rejects an empty name, markup expressions in Name, or using both forms on one element, matching the observed Microsoft WPF compiler checks. Runtime assignment and supported Name dependency-property bindings remain separate APIs.

## Renaming and scope boundaries

A parsed name is a registered key. Assigning `StatusText.Name = "RenamedText"` changes the property without replacing its original `StatusText` registration. Use explicit `UnregisterName`/`RegisterName` calls when changing registration keys. Each page instance retains its own aliases.

FrameworkElement roots include custom CLR control types. Generated code checks the actual root safely; Application and ResourceDictionary roots do not receive FrameworkElement registration calls. Static dictionary factories do not assign instance fields.

Classed ResourceDictionary roots can derive from the portable ResourceDictionary and use generated `InitializeComponent` and resource fields. Static unclassed dictionary factories also compile. See [API inheritance and extensibility](api-extensibility.md) for the corrected sealing restriction, shared classed-dictionary example and remaining dictionary API gaps.

Ordinary resource objects and template-local names do not acquire new page registrations. Class resource fields retain their supported behavior. Existing named 3D resources retain RPF's earlier page-alias extension; this increment does not redefine that contract.

## Compatibility limits

This feature repairs generated page registration. The broader runtime namescope implementation remains partial: descendant lookup/registration does not implement all owning-scope rules, public FindName can still enter template visuals after layout, and ElementName lookup from entirely unmaterialized logical targets still needs logical-ancestor support. A visually attached target can resolve a registered source whose own visual subtree is not materialized.

The [validation record](validation/generated-page-names/README.md) covers named logical content before layout and original-key lookup after temporary Name changes in the shared sample and dashboard. The dashboard also uses a forward ElementName binding to that content. Native Windows/macOS behavior and WPF pixel equivalence remain separate platform gates. GitHub Actions credits are exhausted; current checks run locally.

The fixture also compiles to genuine Microsoft WPF Page/BAML. The extended portable loader handles its object-valued properties, Binding expressions, ControlTemplate visual definitions, type references and optimized TemplateBinding records. The unchanged generated binary passes the four public field/name/alias/forward-binding probes through the real compatibility host on Linux. Template visuals remain deferred until application; their names and connection records do not enter the outer page scope. Source-SDK execution and prebuilt BAML execution remain separate compatibility paths.

The historical frozen actor was unavailable on this machine. This check uses a newly compiled, unchanged-source Microsoft WPF Debug fixture, frozen and hashed before loader edits; it does not claim the historical binary's identity. See the [BAML receipt](../validation/GeneratedPageNames/receipts/baml185/README.md) for inputs, before/after observations and remaining scope. Arbitrary BAML records, Windows/macOS execution and complete WPF parity remain separate work.

Compiled TemplateBinding now retains the exact source dependency property through a parameterized PropertyPath. A shadowing CLR property cannot redirect its reads or notifications, and the loader no longer requires a CLR wrapper for that source property. See the [identity regression receipt](../validation/GeneratedPageNames/receipts/baml-identity/README.md) for the scoped tests and unchanged-binary Linux check. Dependency-property discovery still requires the public static property field; arbitrary BAML and general attached-property discovery remain separate work.

## Allocation measurements

A passive 32-child page fixture uses identical C#/XAML source with the old and new compilers. Pages without names have unchanged construction allocation. Adding registration costs 136 B for one name, 384 B for four and 2,000 B for 32 in the measured cases. Warm lookup of an existing visual name falls from 80 B to 0 B per call. Hidden-content lookup and original-key lookup after renaming become supported, and the page plus named children are collected after release.

The observer runs unchanged against both generated fixture assemblies. These measurements describe bounded allocation and lifetime behavior; elapsed timings collected during concurrent work establish no CPU ranking or native WPF performance comparison. See the [C# measurement project](../benchmarks/GeneratedPageNames.Measurements/README.md).

See [logical content ownership](content-logical-ownership.md), [framework metadata](framework-property-metadata.md) and the [desktop backlog](desktop-compatibility-backlog.md).
