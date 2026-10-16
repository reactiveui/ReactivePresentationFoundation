# XAML writer settings

RPF supplies `System.Xaml.XamlWriterSettings` in System.Xaml. It is a public, nonsealed class derived from `object`, with two public constructors:

```csharp
using System.Xaml;

var settings = new XamlWriterSettings();
var copy = new XamlWriterSettings(settings);
var defaults = new XamlWriterSettings(null!);
```

Both constructor bodies are empty. Each construction creates a distinct object; the copy constructor accepts null and has no settings state to copy. The class declares no other public or protected members: no properties, methods, fields or events. Its inherited `object` members remain available.

The class supports inheritance. A derived constructor can call either base constructor, including the copy constructor with a null or derived source. Constructing `new XamlWriterSettings(derived)` creates an ordinary base instance. Calling the base copy constructor does not copy additional derived state. The required copy parameter is named `settings` and retains the canonical API's nullable-oblivious metadata (`Unknown`), despite accepting null at runtime.

This establishes the settings class contract only. It does not establish settings-reader behavior or writer-pipeline integration.

[Validation and reproduction](../validation/XamlWriterSettings/README.md) compare the selected type's exact public/protected metadata with the WindowsDesktop **10.0.13 reference assembly** and execute an unchanged reference-compiled caller against the separate official managed System.Xaml **10.0.12 runtime oracle** and the actual product. Both comparisons match. The composed-product worker run and independent root rerun each passed **3/3 focused tests**, with whole-file coverage of **4/4 executable lines (100%)** and **zero branches (N/A)**.
