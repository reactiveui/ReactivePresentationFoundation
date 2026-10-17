# Zoom percentage converter

`System.Windows.Documents.ZoomPercentageConverter` converts a document zoom number to percentage text and parses it back. Values use percentage units: `125.0` formats as `125%`.

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Documents;

var converter = new ZoomPercentageConverter();
object label = converter.Convert(125.0, typeof(string), null!, CultureInfo.InvariantCulture);
object zoom = converter.ConvertBack("125%", typeof(double), null!, CultureInfo.GetCultureInfo("en-US"));
if (!ReferenceEquals(zoom, DependencyProperty.UnsetValue))
    Console.WriteLine((double)zoom); // 125
```

`Convert` accepts a `double`. A string or object target produces `0.##` text followed by `%`, using `CultureInfo.CurrentCulture` even when a different culture argument is supplied. A double target returns the value unchanged. NaN and infinity return `DependencyProperty.UnsetValue` for text targets, but remain valid for a double target. Unsupported inputs and targets return the shared unset sentinel.

`ConvertBack` requires a double target. It accepts `int` and `double` values directly and parses strings using the supplied culture. Null culture prevents string parsing. Leading and trailing whitespace is trimmed; for specific cultures, percent positive patterns 0 and 1 remove a trailing percent character and pattern 2 removes a leading character. Pattern 3 does not remove the symbol. This deliberately preserves single-character removal, including its limitations for custom multi-character percent symbols. Neutral cultures do not strip a percent symbol. Parsed NaN and infinity follow the runtime's numeric parsing behavior. Invalid text and anticipated parse exceptions return the same unset sentinel.

This converter does not render documents, change a viewer's zoom, or establish support for the full `DocumentViewer` feature.

## Validation boundary

The final frozen .NET 10 product has raw exact declared public/protected metadata agreement with the genuine 10.0.13 reference; all 118 scalar metadata mutation controls are rejected. Five focused tests pass on .NET 10.0.13, including direct calls from a consumer compiled against the official reference and identity checks for `DependencyProperty.UnsetValue`. Selected-file coverage is 40/40 executable lines and 42/42 branches. Strict .NET 8, 9, 10, and 11 builds complete with zero warnings and errors.

Behavior is supported by retained genuine v10.0.0 source guidance and focused product tests. There is no Windows WPF execution oracle in this evidence, and this is not a whole-PresentationFramework parity claim. See the [retained evidence](validation/zoom-percentage-converter-2026-10-17/README.md).
