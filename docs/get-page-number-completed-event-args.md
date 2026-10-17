# Get-page-number-completed event arguments

`System.Windows.Documents.GetPageNumberCompletedEventArgs` is a public, unsealed `System.ComponentModel.AsyncCompletedEventArgs` subclass in PresentationCore. Its public constructor is `GetPageNumberCompletedEventArgs(ContentPosition contentPosition, int pageNumber, Exception error, bool cancelled, object userState)`; there is no parameterless constructor.

`ContentPosition` and `PageNumber` have public getters and no setters. They describe the requested content position and the first page number on which the element appears. The constructor retains the position reference and signed page number verbatim, including a null position, `ContentPosition.Missing`, negative values, zero, `int.MinValue`, and `int.MaxValue`. It performs no position validation, page lookup, clamping, normalization, or page-number calculation. The `error`, `cancelled`, and `userState` arguments are passed directly to the base constructor; inherited `Error`, `Cancelled`, and `UserState` expose that completion state, including the original error and user-state references.

Both result getters call the inherited `RaiseExceptionIfNecessary()` before returning the stored value. Error and cancellation exception behavior, including error-before-cancellation precedence, is delegated to the BCL `AsyncCompletedEventArgs` implementation. A failed result access wraps the original error in `TargetInvocationException`; cancellation without an error throws `InvalidOperationException`. Inherited completion-state getters remain available when the operation failed or was cancelled.

```csharp
var position = System.Windows.Documents.ContentPosition.Missing;
var state = new object();
var args = new System.Windows.Documents.GetPageNumberCompletedEventArgs(
    contentPosition: position, pageNumber: 7,
    error: null, cancelled: false, userState: state);
int page = args.PageNumber; // 7
bool samePosition = ReferenceEquals(position, args.ContentPosition); // true

System.Windows.Documents.GetPageNumberCompletedEventHandler handler = (sender, e) =>
    Console.WriteLine($"Completed page-number request: {e.PageNumber}");
handler(new object(), args);
```

`GetPageNumberCompletedEventHandler` is a public delegate in the same namespace and assembly with the signature `void (object sender, GetPageNumberCompletedEventArgs e)`. Ordinary invocation passes supplied sender and event-argument references unchanged, including null references and derived argument instances. Combination and removal use normal multicast delegate behavior; the delegate adds no argument validation or result access.

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/GetPageNumberCompletedEventArgsParityV1434/Guidance/GetPageNumberCompletedEventArgs.cs.txt), with its retained license in the same Guidance directory. It uses oblivious nullable annotations and explicit property getters to preserve the canonical public accessor metadata without compiler-generated accessor attributes.

The [validation record](../validation/GetPageNumberCompletedEventArgsParityV1434/README.md) reports raw public/protected metadata equality against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 (147 mutation controls rejected), a genuine-reference caller pass, and eight focused cases passing. Focused coverage was 8/8 executable lines (100%); no branches were measured. The ordinary handler declaration has no executable behavior to cover.

This scope covers the standalone event-data class and delegate only. It does not establish `DocumentPaginator` event integration, asynchronous request execution, a pagination engine, page generation or lookup, invalidation or layout behavior, full WPF parity, acceptance on other target frameworks, or Windows-runtime replay.
