# KeySpline

`System.Windows.Media.Animation.KeySpline` maps a scalar progress value through a cubic Bézier curve with fixed endpoints `(0,0)` and `(1,1)`. `System.Windows.KeySplineConverter` supplies text and constructor-descriptor conversion. These computational APIs do not provide animation timelines, frame scheduling, rendering, or native Windows integration.

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Media.Animation;

var easing = new KeySpline(0.25, 0.1, 0.25, 1.0);
double eased = easing.GetSplineProgress(0.5);
var converter = new KeySplineConverter();
string text = converter.ConvertToInvariantString(easing)!;
var copy = (KeySpline)converter.ConvertFromInvariantString(text)!;
easing.Freeze(); // Share this read-only instance across threads.
```

Both control-point X coordinates must be in `[0,1]`; NaN and infinities fail this check with `ArgumentException`. Y coordinates are unrestricted, allowing overshoot and non-finite values. The default control points `(0,0)` and `(1,1)` give an identity mapping: input, including out-of-range values and NaN, is returned unchanged. For other curves, use finite input in `[0,1]`; the inherited numerical algorithm's behavior outside that domain is not a general extrapolation contract.

A mutable spline belongs to its creating thread. Reading or changing it from another thread throws `InvalidOperationException`. `Freeze()` makes it read-only and permits cross-thread reads; setters then throw, even when assigning the existing value. `Clone()` and `CloneCurrentValue()` copy the control points into mutable instances. `GetAsFrozen()` and `GetCurrentValueAsFrozen()` provide frozen copies (and may reuse an already frozen instance). Assigning unchanged control points does not raise `Changed`; actual changes invalidate the coefficient cache and raise the notification.

The solver preserves the upstream cached coefficients and clamped Newton iteration. Results are approximate rather than an exact symbolic inverse. An independent 60-step bisection check covers 10,000 samples on 200 deterministic curves with control coordinates in `[0,1]`, accepting absolute output error at most `0.0031`. This test tolerance is bounded evidence for those samples, not a universal error bound for arbitrary Y coordinates.

Text conversion uses four numeric tokens: `x1,y1,x2,y2` with invariant culture. Decimal-comma cultures use a semicolon numeric separator. Whitespace separators are accepted. The converter consumes four required tokens without an end-of-input check: trailing extra tokens can be accepted, while a trailing separator can produce an empty-token exception. Null input throws `NotSupportedException`; missing tokens and non-string input throw `InvalidOperationException`; invalid numeric text throws `FormatException`; invalid X coordinates throw `ArgumentException`.

`ToString(provider)` formats the two points using a culture-sensitive numeric separator. Its explicit `IFormattable.ToString(format, provider)` retains the upstream behavior of ignoring the numeric format argument. Converter string output uses the supplied culture's `TextInfo.ListSeparator`, falling back to the invariant separator when culture is null. `InstanceDescriptor` conversion represents the four-double constructor. Unsupported conversions delegate to `TypeConverter`.

Two spline diagnostic keys are retained in neutral resources and 13 official translations. Token errors reuse the existing two `MediaCollectionTokens` keys. Exact exception messages, exception types, null `ParamName`, culture formatting, and regional fallback are checked against retained official XML independently of product resource lookup.

The [validation record](validation/key-spline-2026-10-17/README.md) records raw exact metadata agreement for both API types, focused runtime checks and whole-file coverage. Official source guidance is WPF v10.0.0; metadata comes from the genuine WindowsDesktop 10.0.13 reference. A retained source-oracle project is available but has not been built or run in this verification. No execution of native Windows WPF is claimed.
