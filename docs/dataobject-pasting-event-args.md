# DataObject pasting event arguments

`System.Windows.DataObjectPastingEventArgs` is a public sealed `DataObjectEventArgs` subclass in PresentationCore. Its constructor takes `IDataObject dataObject`, `bool isDragDrop`, and `string formatToApply`. Construction sets `RoutedEvent` to `DataObject.PastingEvent`, preserves `isDragDrop` in `IsDragDrop`, and starts with `CommandCancelled` false.

## Construction and validation

The constructor validates arguments in this order:

1. A null `dataObject` throws `ArgumentNullException` with parameter name `dataObject`.
2. A null `formatToApply` throws `ArgumentNullException` with parameter name `formatToApply`.
3. An empty format throws `ArgumentException` before consulting the data object.
4. The one-argument `dataObject.GetDataPresent(formatToApply)` must return true; otherwise construction throws `ArgumentException`.

The constructor does not enumerate formats or call the two-argument `GetDataPresent` overload. Exceptions from the supplied data object's presence check propagate unchanged. The non-null argument exceptions above have no parameter name.

On success, `SourceDataObject` and `DataObject` hold the same supplied reference, and `FormatToApply` holds the supplied format.

## Original and replacement data

`SourceDataObject` has a getter only and always retains the original reference. This does not freeze or copy the object or its contents. `DataObject` is independently replaceable.

Assigning `DataObject` rejects null with `ArgumentNullException` named `value`, then calls the replacement's `GetFormats(autoConvert: false)`. A null array or an empty array throws `ArgumentException` without a parameter name. Exceptions from `GetFormats` propagate unchanged. These failures leave both the previously selected object and format unchanged.

A nonempty format array accepts the replacement and sets `FormatToApply` to its first element. Selection follows the array's order: there is no sorting, search, or presence check. Even a null or empty first element is stored as supplied. Reassigning the same data object also selects its currently reported first format. `SourceDataObject` remains the original reference throughout.

## Choosing a format

Assigning `FormatToApply` rejects null with `ArgumentNullException` named `value`. Every other value is checked using the current `DataObject.GetDataPresent(value)` one-argument overload. A false result throws `ArgumentException` without a parameter name; an exception from the data object propagates unchanged. Either failure preserves the previous format.

Unlike the constructor, this setter does not reject the empty string itself: it accepts an empty format if the current data object's presence check returns true. Checks use the current object's current response, including after replacement or content changes. Reading `FormatToApply` does not revalidate it, and the replacement-object setter does not use this format setter. A selected format therefore is not a guarantee that later presence checks will succeed.

```csharp
using System.Windows;

var original = new DataObject();
original.SetData("custom", "original value");
var args = new DataObjectPastingEventArgs(original, false, "custom");

var replacement = new DataObject();
replacement.SetData("replacement", "new value");
args.DataObject = replacement; // Selects replacement.GetFormats(false)[0].
args.FormatToApply = "replacement";
// args.SourceDataObject still refers to original.
```

## Cancellation and typed dispatch

The inherited `CancelCommand()` sets `CommandCancelled` permanently for this arguments instance. Repeated calls, setting `Handled` to false, and subsequent object or format changes do not clear cancellation. Cancellation does not prevent these property mutations or direct handler invocation.

`DataObjectPastingEventHandler` has signature `void (object sender, DataObjectPastingEventArgs e)`. The protected `InvokeEventHandler` override casts the delegate to this exact type and invokes it with the supplied sender and the current arguments instance. Sender and argument identity are preserved. An incompatible delegate throws `InvalidCastException`; a null delegate throws `NullReferenceException`. Ordinary delegate invocation preserves multicast order and propagates handler exceptions, stopping later handlers.

## Validation scope

The fixture in `validation/DataObjectPastingEventArgsParityV1547` retains canonical dotnet/wpf guidance, a caller compiled against genuine WindowsDesktop reference assemblies, physical candidate-closure checks, metadata comparison infrastructure, and focused construction, mutation, dispatch, and production-`DataObject` cases. The accepted frozen v1560 root results report a strict fifth build with 0 warnings and 0 errors in 85.96 seconds, covering six modules and 1,103 PDB sources. Raw public/protected metadata comparison passed for the arguments and delegate, rejecting all 319 and 159 leaf mutations respectively. The caller was compiled against genuine WindowsDesktop 10.0.13 reference assemblies and executed against the candidate; the focused run on actual .NET 10.0.13 passed all 5 tests with 0 skipped.

Whole-file coverage for `DataObjectPastingEventArgs.cs` passed at 29/29 executable lines and 10/10 branches (100% each). The coverage manifest also selects the delegate file, whose declaration has no executable lines and is therefore N/A for coverage. These results cover the event-data primitive, its delegate, and direct dispatch behavior; they do not establish an automatic paste or clipboard engine.

The root evidence dossier and archive seal are accepted. Current receipts are in `/tmp/recovery-v1560-results`, including `DataObjectPastingEventArgs-comparison.json`, `DataObjectPastingEventHandler-comparison.json`, `DataObjectPastingEventArgsParityV1547-focused-launcher`, and `DataObjectPastingEventArgsParityV1547-whole-source-coverage.json`.

Durable accepted evidence: [sealed archive](validation/dataobject-events-2026-10-17/evidence.tar.gz), [SHA-256 manifest](validation/dataobject-events-2026-10-17/SHA256SUMS), and [root dossier](validation/dataobject-events-2026-10-17/README.md). Receipts listed above are retained inside the archive under `results/initial/`; `/tmp` paths identify their original execution locations. The independent seal verified the outer archive checksum, every inner checksum, actor/runner/tool binary pins, and all nine selected production-source comparisons.
