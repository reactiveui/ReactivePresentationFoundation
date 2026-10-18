# Embedded object metrics

`System.Windows.Media.TextFormatting.TextEmbeddedObjectMetrics` is a public, nonsealed class deriving directly from `System.Object`. The PresentationCore implementation supplies one public constructor, `TextEmbeddedObjectMetrics(double width, double height, double baseline)`, and three getter-only, nonvirtual `double` properties: `Width`, `Height` and `Baseline`.

The bounded WPF 10.0.13 contract has actual-product tests, exact public metadata comparison, genuine-reference consumer replay and whole new-file coverage. The [dated validation record](validation/text-embedded-object-metrics-2026-10-18/README.md) records the executed gates and their limits.

## Construction and storage

The constructor stores each supplied double directly, and each getter returns its corresponding stored value. It performs no validation, arithmetic, clamping or normalization. Width, height and baseline are independent: negative dimensions and a baseline outside the height are accepted by the source contract. The baseline's upstream description is relative to the run height; the container does not calculate a ratio or enforce any relationship.

```csharp
using System.Windows.Media.TextFormatting;

var metrics = new TextEmbeddedObjectMetrics(width: 20, height: 12, baseline: 9);
double width = metrics.Width;       // 20
double height = metrics.Height;     // 12
double baseline = metrics.Baseline; // 9
```

All supplied `double` bit patterns are retained directly, including positive and negative zero, finite values, subnormals, infinities and NaN signs and payloads. These statements describe the inspected constructor/getter source; they are not observations from genuine Windows WPF execution. There are no public setters or other declared public mutation methods.

## Identity and derivation

The class declares no equality operators, `Equals` override or `GetHashCode` override, and implements no equality interface. It retains `System.Object` reference equality: two distinct base-class instances with identical dimensions remain unequal. Hash codes are object hashes, not coordinate hashes, and may collide.

```csharp
var first = new TextEmbeddedObjectMetrics(20, 12, 9);
var second = new TextEmbeddedObjectMetrics(20, 12, 9);
bool sameObject = first.Equals(first); // true
bool sameValues = first.Equals(second); // false
```

Ordinary derivation is allowed because the class is nonsealed and its constructor is public. Its getters are nonvirtual. A derived class can introduce its own behavior, including equality overrides; the base container does not define coordinate-based equality for it.

## Scope

The implementation supplies only the independent metrics container. It supplies no `TextEmbeddedObject`, `TextFormatter` or native integration, embedded-object producer, glyph or text measurement, line breaking, layout or rendering. Constructing this class alone does not cause an object to participate in text formatting. Public metadata comparison, actual-product tests, 38 public SDK-consumer checks and 100% coverage of the new file’s seven executable lines validate this bounded contract. Its measured branch denominator is zero (N/A). Full WPF parity and genuine Windows runtime behavior remain unclaimed.
