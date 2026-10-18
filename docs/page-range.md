# Page ranges

`System.Windows.Controls.PageRange` is a mutable value type representing inclusive start and end page bounds. Page numbers conventionally start at 1; constructors and setters retain every integer without validation or ordering, including zero, negative values, reversed bounds and `Int32` extremes. `default(PageRange)` has two zero bounds.

```csharp
using System.Windows.Controls;

var range = new PageRange(pageFrom: 1, pageTo: 4);
range.PageTo = 6;
var single = new PageRange(page: 3);
```

The single-page constructor sets both bounds to its argument. Struct assignment copies the bounds. Typed and object equality and the `==`/`!=` operators compare both bounds; object equality rejects null and other types. `GetHashCode()` delegates to `ValueType`; callers must not persist or assume particular numeric hashes. The type does not implement `IEquatable<PageRange>`.

`ToString()` emits one invariant number when bounds match, or two invariant numbers using a template selected by `CurrentUICulture`. Changing `CurrentCulture` does not change resource selection or numeric formatting. Czech uses `{0}–{1}` with U+2013 EN DASH; neutral English and twelve other retained translations use `{0}-{1}` with an ASCII hyphen. Thus `(1, 6)` produces `1–6` under Czech UI culture and `1-6` under English UI culture. Reversed or negative bounds are formatted as stored.

[The dated validation record](validation/page-range-2026-10-18/README.md) records exact genuine REF/runtime metadata, strict integrated build 3060 and three passing integrated cases 3063, whole two-file 100% line/branch coverage (zero helper branches are N/A), and fresh bounded genuine implementation IL observations on Linux. Localized formatting tests use source-derived expectations from fourteen original catalogs; genuine `ToString`, resource loading and native initialization remain unobserved. The pinned shared archive passed independent extraction review 3073; commit/push remain pending. Print dialogs, page-selection UI, pagination, print jobs, printer integration and Windows/native WPF parity are outside this contract.
