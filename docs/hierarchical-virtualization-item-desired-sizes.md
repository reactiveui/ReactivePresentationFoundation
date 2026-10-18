# Hierarchical item desired sizes

`System.Windows.Controls.HierarchicalVirtualizationItemDesiredSizes` stores eight `System.Windows.Size` values describing hierarchical items in logical and pixel units. The constructor copies its arguments; each getter returns a size by value. This standalone value contract supplies no virtualizing panel, item realization, scrolling or layout engine.

## Construction and getters

The constructor takes all eight sizes in this order. It stores them independently, without calculating totals, converting units or checking relationships between them.

| Position | Constructor parameter | Getter |
| --- | --- | --- |
| 1 | `logicalSize` | `LogicalSize` |
| 2 | `logicalSizeInViewport` | `LogicalSizeInViewport` |
| 3 | `logicalSizeBeforeViewport` | `LogicalSizeBeforeViewport` |
| 4 | `logicalSizeAfterViewport` | `LogicalSizeAfterViewport` |
| 5 | `pixelSize` | `PixelSize` |
| 6 | `pixelSizeInViewport` | `PixelSizeInViewport` |
| 7 | `pixelSizeBeforeViewport` | `PixelSizeBeforeViewport` |
| 8 | `pixelSizeAfterViewport` | `PixelSizeAfterViewport` |

```csharp
using System.Windows;
using System.Windows.Controls;

var sizes = new HierarchicalVirtualizationItemDesiredSizes(
    logicalSize: new Size(1, 2),
    logicalSizeInViewport: new Size(3, 4),
    logicalSizeBeforeViewport: new Size(5, 6),
    logicalSizeAfterViewport: new Size(7, 8),
    pixelSize: new Size(9, 10),
    pixelSizeInViewport: new Size(11, 12),
    pixelSizeBeforeViewport: new Size(13, 14),
    pixelSizeAfterViewport: new Size(15, 16));
Size cachedAfter = sizes.PixelSizeAfterViewport;
cachedAfter.Width = 99; // sizes.PixelSizeAfterViewport remains (15, 16)
```

The getters have no setters. The public struct, members and backing fields retain canonical mutable metadata: there is no readonly struct/member marker and no `IEquatable<T>`. `default(HierarchicalVirtualizationItemDesiredSizes)` contains eight zero sizes, not `Size.Empty` sentinels. The constructor adds no validation to the existing [Size contract](size-contracts.md); Empty, NaN and positive infinity can be retained.

## Equality and hashing

`==` requires all eight corresponding sizes to compare equal through `Size.operator ==`; `!=` succeeds when any pair compares unequal. Typed `Equals(HierarchicalVirtualizationItemDesiredSizes comparisonItemSizes)` and boxed `Equals(object oCompare)` delegate to this operator comparison. Null and unrelated objects compare unequal.

`Size.Equals` considers corresponding NaN dimensions equal, while size operators use double comparisons. Therefore two item values containing the same NaN compare unequal through `==` and both Equals overloads, and `!=` returns true. Signed zero compares equal; matching positive infinities and matching Empty values also compare equal.

`GetHashCode()` XORs all eight size hashes. Reordering sizes can preserve the hash, and equal pairs cancel; matching hashes do not establish equality. Hash codes are unsuitable as persistent identifiers.

## Validation boundary

The [dated record](validation/hierarchical-virtualization-item-desired-sizes-2026-10-18/README.md) records historical actual private builds and six item methods expanding to 28 passing cases. Fresh recovered evidence confirms exact genuine REF/runtime metadata and whole-file coverage of 43/43 executable lines and 30/30 branches, both 100%.

Fresh bounded genuine implementation IL observations on Linux (v3043/v3050) matched candidate item observations, including all eight changed positions. Raw numeric hashes remain retained; only 30 hash-pair equality relationships across the six-case/five-type cohort are normalized in separate trees, so no absolute hash compatibility follows. Integrated strict build 3060 and all 28 item cases 3063 passed. The pinned shared archive passed independent extraction review 3073; commit/push remain pending. No Windows execution, virtualization, layout or native behavior is established.
