# ContentControl and UserControl markup

`ContentControl` implements `IAddChild` and declares `Content` as its content property. `UserControl` inherits both contracts, so a custom view can receive implicit content without redeclaring an interface or adding a markup shim:

```csharp
public sealed class SummaryView : System.Windows.Controls.UserControl
{
}
```

```xml
<local:SummaryView>
  <TextBlock Text="Ready for the next shift" />
</local:SummaryView>
```

## Override markup admission

The canonical protected virtual `AddChild(object value)` and `AddText(string text)` hooks receive actual interface calls. A derived control can validate content and delegate to the base implementation. `AddText` delegates through virtual `AddChild`; the existing `Content` setter performs the mutation and retains its rendering, binding, template and reentry behavior.

The base admits an object when content is empty, rejects a second nonnull object, and accepts null to clear content. Text is passed unchanged, including empty or whitespace strings. A null text value follows the null child path. These are the supported RPF admission rules; exact native WPF null, whitespace and exception timing remain unverified.

Interface entry checks the creating dispatcher before invoking derived hooks. Public interface parameters, protected hook parameters and the Content property preserve the WPF reference API's oblivious nullable contracts, including ordinary strict nullable-enabled consumers.

## Portable XAML

The existing custom CLR route delivers objects and significant text through `IAddChild`. Explicit custom `.Content` and supported canonical inherited owners use static C# property access or casts, allowing the C# compiler to validate inheritance. The compiler does not load application assemblies to discover content properties.

This slice also admits plain text for canonical ContentControl and UserControl. Other built-in controls retain their existing supported XAML forms. Complete WPF whitespace processing and arbitrary content-property discovery remain further work.

## Remaining content work

Content rendering uses the visual ownership pipeline. The subsequent [logical content increment](content-logical-ownership.md) adds automatic logical adoption, enumeration of actual adopted content and the canonical `OnContentChanged(oldContent, newContent)` hook. Panel's collection factory and its canonical two-owner collection constructor are a separate ownership feature.

## Examples and validation

The [shared desktop example](../samples/DecoratorContent/README.md) uses a sealed custom UserControl with implicit visual content, explicit `CustomView.Content` and plain text. The dashboard catalog adds a custom UserControl around its live operator-summary binding. Linux software-Skia checks validate actual content, displayed visual ancestry, positive layout bounds and a 934-pixel change after one owner-thread model notification. The sample's 720×720 software and native-host captures match; its actual generated application completes load, close, unload and dispatcher shutdown. Shared sample and dashboard sources also compile with Microsoft WPF Page/BAML using reference pack 10.0.13, with zero warnings/errors.

An [ordinary WPF-compiled caller](../validation/ContentControlMarkup/README.md) was frozen before the product changes. On the previous products, two existing-content controls passed, one metadata check returned failure and five entries raised `EntryPointNotFoundException`. The unchanged caller passes all eight entries on the new products. Selected reference declarations also match the inherited interfaces/attributes, virtual slots, parameter names and nullable contracts. These checks establish the selected declarations and RPF behavior, rather than native WPF runtime ordering.

The Linux .NET 10.0.12 presentation suite passes all 1359 cases, including 16 new rendering, virtual-dispatch, exact-text/null, dedicated foreign-thread, template-reentry and binding checks. Unchanged Skia and compatibility actors pass 159 and 10 cases respectively. Product and test builds use the repository's strict warning/analyzer policy. All 365 SDK/compiler cases pass, including 44 new source diagnostics and actual generated C# execution cases with the real Skia text service.

The [C# allocation observer](../benchmarks/ContentControlMarkup.Measurements/README.md) ran the same frozen actor in 16 fresh processes per phase. Warmed ContentControl and UserControl construction remained 1832 bytes each. Eight existing property mutation/read cases remained at zero bytes per operation; the four newly available interface/virtual cases also measured zero bytes per operation. Exact dispatch counters, dedicated foreign-thread rejection and an allocating GC control passed. Timing under concurrent builds is diagnostic only; these results establish no CPU speed ranking or native WPF performance comparison.

See the [scoped evidence](validation/content-control-markup/README.md) for final regression gates, compiler diagnostics, rendered outputs and execution limits. Native Windows and macOS verification remain pending. The aggregate control inventory remains 53 partial, 132 missing and none complete.
