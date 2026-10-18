# Minimum and maximum paragraph widths

`System.Windows.Media.TextFormatting.MinMaxParagraphWidth` in PresentationCore stores the smallest and largest paragraph widths that can fully contain specified text content. Its value contract consists of getter-only `double MinWidth` and `double MaxWidth`, typed and object equality, `IEquatable<MinMaxParagraphWidth>`, `==`, `!=`, and `GetHashCode()`.

This guide describes the RPF value implementation and pinned WPF source. The [dated validation record](validation/minmax-paragraph-width-2026-10-18/README.md) records actual-product tests, public metadata comparison, consumer replay and coverage.

## Construction and default values

There is no public constructor accepting widths and no public factory or implemented formatter producer for populated width pairs in this slice. The constructor `internal MinMaxParagraphWidth(double minWidth, double maxWidth)` stores its two arguments directly. It does not validate ordering, reject negative or nonfinite values, or normalize the stored floating-point bits. Reflection used by a fixture to reach that constructor is not a consumer API.

Ordinary struct initialization yields two positive zeros:

```csharp
using System.Windows.Media.TextFormatting;

MinMaxParagraphWidth first = default;
MinMaxParagraphWidth second = new();

double minimum = first.MinWidth;       // 0.0
double maximum = first.MaxWidth;       // 0.0
bool same = first == second;           // true
bool typedSame = first.Equals(second); // true
int hash = first.GetHashCode();        // 0
```

Both properties return their stored component without calculation. The public struct is nonreadonly, but exposes no setters or other public mutation operation.

## Equality and hashing

Equality compares the corresponding components with `double` operator `==`. The operators, `Equals(MinMaxParagraphWidth value)`, `Equals(object obj)` and `IEquatable<MinMaxParagraphWidth>` dispatch share that rule. There is no declared static `Equals(left, right)` overload. Object equality returns false for null and objects of other types.

Consequently, positive and negative zero compare equal. Corresponding infinities compare equal when their signs match. A NaN in either component makes a pair unequal even to a copy of itself; typed and interface equality do not use `Double.Equals`, which treats NaNs as equal. These cases concern values supplied internally; they do not imply a public way to construct arbitrary width pairs.

`GetHashCode()` returns `MinWidth.GetHashCode() ^ MaxWidth.GetHashCode()`. Signed zeros have matching hashes. The .NET double hash also normalizes NaN encodings, so unequal NaN-containing pairs can share a hash. XOR is commutative: swapped components collide, and equal-component pairs hash to zero. Compare values with their equality methods or operators, never by hash alone. Collection behavior follows this equality rule, including the nonreflexive NaN case.

## Scope

The implementation supplies the width-pair value contract only. It supplies no `TextFormatter` or `NativeTextFormatter` integration, text measurement, line breaking, layout or rendering. The [validation record](validation/minmax-paragraph-width-2026-10-18/README.md) distinguishes genuine metadata from portable candidate execution. Genuine Windows WPF runtime execution remains unperformed.
