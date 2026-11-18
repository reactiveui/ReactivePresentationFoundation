# ResourceDictionary value hooks

RPF supports the WPF protected extension point `ResourceDictionary.OnGettingValue(object key, ref object value, out bool canCache)`. An ordinary derived dictionary can replace a requested resource through `value` and control whether a retained consumer may cache that result. Applications that already override this WPF API keep the same method declaration.

```csharp
public class ThemeResources : System.Windows.ResourceDictionary
{
    public object CurrentAccent { get; set; } = "Blue";

    protected override void OnGettingValue(
        object key, ref object value, out bool canCache)
    {
        base.OnGettingValue(key, ref value, out canCache);
        if (Equals(key, "Accent"))
        {
            value = CurrentAccent;
            canCache = false;
        }
    }
}
```

Add a stored `"Accent"` entry first; this hook transforms a found resource rather than manufacturing missing keys. Install the derived dictionary in an element's merged dictionaries and use a normal DynamicResource expression. A false permission keeps the element's resource resolution dirty, so its next effective-value read or layout pass requests the current value even when the dictionary's stored entries have not changed. It does not schedule a timer, redraw, or immediate settling loop. For updates that must proactively invalidate rendering, mutate the dictionary entry using the existing indexer.

The base hook preserves the stored value and returns `canCache = true`. RPF invokes the hook outside its storage lock on the dictionary owning the successful local entry. Merged wrappers forward that owner's result and permission without calling their own hooks. Public indexer and `TryGetValue` requests receive fresh transformed values; a true permission allows consumer caching but does not force transformed values back into raw dictionary storage. Ordinary cacheable implicit styles and dynamic resources keep their existing cache path until a real mutation invalidates it.

`ContainsKey` checks existence without executing the hook. Missing lookups and raw local snapshots (`Keys`, `Values`, enumeration and `CopyTo`) also bypass it. These invocation/default/cache policies are explicit RPF behavior. Public WPF reference declarations establish the extension point's signature, but do not certify native WPF invocation counts, merged-wrapper ordering, default implementation or precise cache timing. Native Windows behavior has not been measured here.

The override runs on the requesting thread; RPF does not marshal it to a dispatcher. Raw dictionary storage retains its existing synchronization, while UI dependency objects retain their owner-thread checks. An override that returns or mutates a UI object must follow that object's threading rules and synchronize its own mutable state when shared by multiple requesting threads.

An override may replace a found value with null: `TryGetValue` still returns true, and lookup stops at that winning dictionary rather than continuing to a lower merged dictionary or ancestor. The existing `FrameworkElement.FindResource` wrapper treats a null result as missing and throws `KeyNotFoundException`; that separate limitation is retained and recorded by the independent null-result probe.

Cache permission reaches FrameworkElement's implicit styles, local DynamicResource expressions and template DynamicResource expressions. A volatile template result does not skip later local expressions. Existing expression replacement and callback failure fences remain authoritative. Other retained resource consumers, including implicit DataTemplate selection in ContentControl and HeaderedItemsControl, still need cache-permission integration. This feature adds no dictionary or element instance fields, transformed-value cache, persistent map or per-request delegate.

A callback that assigns an explicit Style during implicit lookup wins before style setters are collected. A later resource callback that replaces or clears the local Style schedules the existing bounded settling pass so the final selected style and its setters agree. Merely returning `canCache = false` does not schedule that follow-up.

This feature does not complete ResourceDictionary API parity. The subsequent [merged-collection correction](resource-dictionary-collections.md) replaces RPF's earlier `ObservableCollection<ResourceDictionary>` return signature with WPF's canonical `Collection<ResourceDictionary>` getter. Historical hook measurements predate that repair and use reflection once during collection setup to bypass the old ABI gap; their timed lookup loops are ordinary typed C# operations. The genuine hook fixture exercises the canonical hook independently of that property.

Run the focused tests with the repository's normal Presentation test project and select `ResourceDictionaryValueHookTests`. The standalone `benchmarks/ResourceValueHooks.Measurements` project compiles against genuine WPF references; replay its unchanged DLL using the existing portable compatibility host. `Ordinary` covers direct/deep merged lookup and a warm dynamic-resource read. `Hooks` reports the old runtime as unsupported and measures direct, cacheable and volatile hook consumers only when actual override dispatch works. Allocation and elapsed-tick observations describe the measured Linux runtime; they are not comparisons with native WPF speed or a claim of complete platform validation.

The worker's feature gate passes 18 focused cases from the exact committed source and 1,439 unchanged existing cases using its last successfully compiled full actor on the final runtime. The older actor includes 13 overlapping hook cases, which are counted once. [Validation receipts](validation/resource-value-hooks/README.md) distinguish these actors, the rejected style-authority candidate, independent review and allocation observations.

The dashboard and [DecoratorContent fixture](../validation/DecoratorContent/Fixture/README.md) share a classed `ShiftThemeDictionary` that overrides this hook and calls its base implementation. Its historical validation probe recorded actual consumer requests during an accent replacement before making its own direct dictionary lookup, then checked brush identity and rendered pixel changes. See the [validation guide](../validation/DecoratorContent/README.md) for its current build limitations.
