# Hierarchical header desired sizes

`System.Windows.Controls.HierarchicalVirtualizationHeaderDesiredSizes` pairs two `System.Windows.Size` values describing a hierarchical header: `LogicalSize` in logical units and `PixelSize` in pixels. The caller supplies both measurements; this value does not calculate or convert them.

```csharp
using System.Windows;
using System.Windows.Controls;

var header = new HierarchicalVirtualizationHeaderDesiredSizes(
    logicalSize: new Size(1, 1),
    pixelSize: new Size(120, 24));

Size logical = header.LogicalSize; // (1, 1)
Size pixel = header.PixelSize;     // (120, 24)
pixel.Width = 200;                 // header.PixelSize.Width remains 120
```

The constructor copies both values, and the getter-only properties return copies. Changing an input or a retrieved `Size` cannot change the stored measurements. The containing type is an ordinary struct with no public setters. To use different measurements, construct another value. Its default value contains two zero sizes, distinct from `Size.Empty`.

Equality requires both sizes to match using the `Size` operators. `==`, `!=`, typed `Equals` and boxed `Equals` follow that rule; boxed equality rejects null and other types. This differs from calling `Size.Equals` directly when a dimension is NaN:

```csharp
var value = new HierarchicalVirtualizationHeaderDesiredSizes(
    new Size(double.NaN, 1), new Size(120, 24));
var copy = value;
bool sizesEqual = value.LogicalSize.Equals(copy.LogicalSize); // true
bool headersEqual = value.Equals(copy);                      // false
// value == copy is false; value != copy is true
```

`Size.Empty`, positive infinity and signed zero retain their [Size value behavior](size-contracts.md). The header constructor adds no validation. Hashing combines the two size hashes with exclusive OR: equal components cancel, and exchanging the sizes leaves the hash unchanged. A matching hash does not establish equality; do not use it as a persistent identifier.

The [dated validation dossier](validation/hierarchical-virtualization-header-desired-sizes-2026-10-18/README.md) records exact genuine WPF 10.0.13 REF/runtime metadata, whole-file **10/10 executable lines and 6/6 branches (100% each)**, fresh bounded genuine implementation IL observations on Linux, strict integrated build 3060 and 16 passing integrated cases 3063. The pinned shared archive passed independent extraction review 3073; Publication is recorded in Git history. This value contract establishes no virtualizing panel, header measurement, scrolling, item realization or layout integration.
