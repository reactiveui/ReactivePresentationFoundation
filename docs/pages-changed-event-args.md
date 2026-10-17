# Pages-changed event arguments

`System.Windows.Documents.PagesChangedEventArgs` is a public, unsealed `EventArgs` subclass in PresentationCore. Its public constructor takes two signed `int` parameters named `start` and `count`; there is no parameterless constructor.

`Start` and `Count` have public getters and no setters. `Start` describes the zero-based first changed page, and `Count` describes the number of consecutive changed pages. The documented convention for an unknown count is `int.MaxValue`. Both properties return their constructor arguments verbatim, including negative values, zero, `int.MinValue`, and `int.MaxValue`. The constructor performs no validation, clamping, normalization, or page-range arithmetic, and does not calculate an ending page.

```csharp
var args = new System.Windows.Documents.PagesChangedEventArgs(start: 3, count: 7);
int firstPage = args.Start; // 3
int changedPages = args.Count; // 7
var unknown = new System.Windows.Documents.PagesChangedEventArgs(0, int.MaxValue);
var retained = new System.Windows.Documents.PagesChangedEventArgs(-1, int.MinValue);
int retainedCount = retained.Count; // int.MinValue

System.Windows.Documents.PagesChangedEventHandler handler = (sender, e) =>
    Console.WriteLine($"Changed range starts at {e.Start}, count {e.Count}");
handler(new object(), args);
```

`PagesChangedEventHandler` is a public delegate in the same namespace and assembly with the signature `void (object sender, PagesChangedEventArgs e)`. Ordinary delegate invocation passes the supplied sender and event-argument references unchanged, including null references and derived argument instances. Delegate combination and removal use normal multicast delegate behavior; the delegate adds no argument validation.

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/PagesChangedEventArgsParityV1419/Guidance/PagesChangedEventArgs.cs.txt), with its retained license in the same Guidance directory. It uses oblivious nullable annotations and explicit property getters to preserve the canonical public accessor metadata without compiler-generated accessor attributes.

The [validation harness](../validation/PagesChangedEventArgsParityV1419/README.md) targets .NET 10.0.13. Its metadata comparison uses genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies, and its caller is compiled against those reference assemblies before execution against the candidate implementation. 7 focused cases passed; whole-file executable coverage was 6/6 lines (100%). There were zero executable branch outcomes, so branch coverage is N/A. Raw metadata equality and 117 class and 159 delegate leaf mutation rejections passed. The genuine-reference caller passed on actual .NET 10.0.13. See the [accepted evidence record](validation/document-data-contracts-2026-10-17/README.md).

This scope covers the standalone event-data class and delegate only. It does not establish `DocumentPaginator` event integration, a pagination engine, page generation, invalidation or layout behavior, full WPF parity, acceptance on other target frameworks, or Windows-runtime replay.
