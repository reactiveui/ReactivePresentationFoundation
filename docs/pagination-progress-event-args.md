# Pagination-progress event arguments

`System.Windows.Documents.PaginationProgressEventArgs` is a public, unsealed `EventArgs` subclass in PresentationCore. Its public constructor takes two `int` parameters named `start` and `count`; there is no parameterless constructor.

`Start` and `Count` have public getters and no setters. They retain the constructor arguments verbatim as independent values. The documented meanings are the zero-based first page paginated and the number of continuous pages paginated, respectively, but the constructor performs no validation, normalization, range calculation, or overflow arithmetic. Negative values, zero, `int.MinValue`, and `int.MaxValue` are accepted unchanged. Repeated reads are stable, and separate instances retain independent payloads.

```csharp
using System.Windows.Documents;

var args = new PaginationProgressEventArgs(start: int.MaxValue, count: -1);
bool retained = args.Start == int.MaxValue && args.Count == -1; // true

var sender = new object();
PaginationProgressEventHandler handler = (source, data) =>
{
    bool sameSender = ReferenceEquals(sender, source); // true on this invocation
    bool sameArgs = ReferenceEquals(args, data);       // true on this invocation
};
handler(sender, args);
```

`PaginationProgressEventHandler` is a public delegate in the same namespace and assembly with signature `void (object sender, PaginationProgressEventArgs e)`. Invocation passes the sender and argument references unchanged. The delegate itself imposes no null validation: null sender and argument references can reach a handler, whose own body determines how they are handled. Ordinary multicast composition, invocation order, and removal apply.

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/PaginationProgressEventArgsParityV1420/Guidance/PaginationProgressEventArgs.cs.txt), with its retained license in the same Guidance directory. It uses oblivious nullable annotations and explicit property getters to preserve the canonical public accessor metadata without compiler-generated accessor attributes.

The [validation harness](../validation/PaginationProgressEventArgsParityV1420/README.md) targets .NET 10.0.13. Its metadata comparison uses genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies, and its caller is compiled against those reference assemblies before execution against the candidate implementation. 8 focused cases passed; whole-file executable coverage was 6/6 lines (100%). There were zero executable branch outcomes, so branch coverage is N/A. Raw metadata equality and 117 class and 159 delegate leaf mutation rejections passed. The genuine-reference caller passed on actual .NET 10.0.13. See the [accepted evidence record](validation/document-data-contracts-2026-10-17/README.md).

This scope covers the standalone event-data primitive and delegate only. It does not establish pagination event integration, a pagination engine, document layout, full WPF parity, acceptance on other target frameworks, or Windows-runtime replay.
