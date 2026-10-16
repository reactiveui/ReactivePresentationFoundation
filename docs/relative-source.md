# Relative binding sources

RPF implements `System.Windows.Data.RelativeSource` as an extensible `MarkupExtension` with the WPF constructors, initialization interface, shared instances and canonical enum values. Existing WPF source can keep its relative bindings when changing to the RPF SDK.

```xml
<Border Width="48" Height="{Binding Width, RelativeSource={RelativeSource Self}}" />
<Border Height="{Binding Width, RelativeSource={RelativeSource FindAncestor,
                AncestorType={x:Type Border}, AncestorLevel=2}}" />
<TextBlock Text="{Binding RelativeSource={RelativeSource PreviousData}}" />
```

`Self` observes the target. `TemplatedParent` observes the element's actual template owner. `FindAncestor` selects the requested matching occurrence, including derived types, following visual parents and falling back to logical ownership. It follows reparenting of an intermediate ancestor. `PreviousData` uses item occurrences rather than equality, so duplicate items and a preceding null item remain distinguishable. It follows replacements, resets, moves and the separate tab-header host.

The XAML compiler accepts default or declared CLR namespace prefixes for ancestor types, including nested `{x:Type ...}` syntax and normal whitespace. Malformed types, extensions and unknown prefixes produce source-located build errors. The Operations Dashboard's **Relative binding sources** window exercises resizing, reparenting and item moves through actual generated click handlers.

## Initialization and portable policies

Set an ancestor type before `ISupportInitialize.EndInit` or `ProvideValue`. Ancestor levels start at one. Once selected, the mode cannot change to a different mode. Nonancestor instances return the corresponding shared instance from `ProvideValue`.

The portable three-argument constructor applies ancestor qualifiers only in `FindAncestor` mode. Other valid modes ignore irrelevant constructor qualifiers; assigning ancestor properties afterward still requires `FindAncestor`. Default initialization and serialization edge policies, including omitting level one, remain subject to a future Windows comparison. The genuine WPF references validate source and API shape; RPF execution on Linux does not establish native WPF behavior for those edges.

## Reentry, exceptions and ownership

Bindings retain owner-thread checks and detach their subscriptions when disposed or replaced. Relative ancestor and item invalidations carry authority through application getters and subscription add/remove accessors, preventing an older refresh from overwriting or clearing a nested winner. Existing bounded target-transfer processing remains in place. This guarantee covers relative parent/occurrence revisions and disposal; it does not establish general same-context INPC reentry compatibility.

Normal public collection subscribers retain their positions. If a relative binding throws, RPF attempts the remaining eligible private relative consumers and then propagates the original error at the failing subscriber's position. Late additions, retired subscriptions and superseded outer notifications are excluded. An earlier owner or unrelated public callback can still stop dispatch before a relative consumer runs. This is the documented portable error policy pending native comparison.

## Compatibility and measured costs

WPF enum values are `PreviousData=0`, `TemplatedParent=1`, `Self=2`, `FindAncestor=3`. Earlier RPF builds used different values: rebuild RPF applications and review persisted RPF numeric values. Ordinary WPF source requires no migration to an RPF-specific API.

On the available Linux host, the same allocation actor measured:

| Operation | Published baseline | Relative-source candidate |
| --- | ---: | ---: |
| Source-observer object | 136 B | 160 B |
| Expression construction and disposal | 1,472 B | 1,496 B |
| Ordinary binding attachment and disposal | 5,424.5856 B | 5,448.5856 B |
| Ordinary `ItemsControl` construction | 7,089.1616 B | 7,033.1616 B |
| 100,000 template-owner writes and bound reads | 21,599,960 B | 21,599,960 B |

Relative-only costs are separate: first private consumer registration uses 328 B, and its context helper uses 40 B. Warm private committed delivery allocates 0 B across 1,000 notifications, alongside a positive 24 B allocation control. The registration measurement does not represent a whole binding's first-subscription cost. These are allocation measurements, not a throughput comparison with native WPF. Shared-host timing variation does not establish a speed improvement.

Validation includes unchanged genuine-reference and actual-SDK callers, operational and physical-thread tests, callback failures, positive subscription and GC ownership controls, generated XAML, dashboard interaction and real Skia pixels. Linux managed/raster checks do not certify native Windows or macOS behavior. Full WPF parity remains tracked in the API worklist.

The [validation receipt](validation/relative-source/README.md) records the exact source/product epochs, measured costs, preserved failures and remaining limits. The [C# fixtures](../validation/RelativeSource/README.md) provide reproducible source and SDK checks.
