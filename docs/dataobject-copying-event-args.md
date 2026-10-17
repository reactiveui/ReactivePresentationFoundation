# Data-object copying event arguments

`System.Windows.DataObjectCopyingEventArgs` is a public, sealed
`DataObjectEventArgs` subclass in PresentationCore. It carries an `IDataObject`
payload for `DataObjectCopyingEventHandler(object sender, DataObjectCopyingEventArgs e)`.

## Construction and payload

The public constructor takes `IDataObject dataObject, bool isDragDrop`. It
initializes the inherited routed event with the real `DataObject.CopyingEvent`,
then rejects a null payload with `ArgumentNullException` whose `ParamName` is
`dataObject`. Both flag values are accepted.

The getter-only `DataObject` property returns the supplied reference unchanged.
Construction and property access do not clone the payload, enumerate formats,
read data, or call any other `IDataObject` member. A custom implementation whose
members throw can therefore be carried as an opaque payload. Changes made to a
mutable payload remain visible through the same reference.

`CopyingEvent` is registered on `DataObject` with the name `Copying`, bubble
routing strategy, and `DataObjectCopyingEventHandler` handler type. Initially,
`Source` and `OriginalSource` are null and `Handled` is false. The inherited
`IsDragDrop` getter preserves the constructor flag; supplying true records state
on these arguments.

`CommandCancelled` initially returns false. Calling inherited `CancelCommand()`
sets it permanently to true, including after repeated calls. Changing `Handled`
does not clear cancellation or change the payload.

## Typed dispatch

The protected `InvokeEventHandler(Delegate genericHandler, object genericTarget)`
override strictly casts its delegate to `DataObjectCopyingEventHandler`, then
invokes it with `genericTarget` and the current arguments instance. Sender and
argument identity are preserved, including a null sender.

Multicast handlers run in registration order and see changes made by earlier
handlers to the same arguments. A handler exception propagates unchanged and
stops later handlers. A null delegate throws `NullReferenceException` on
invocation. An unrelated delegate, including `RoutedEventHandler` or
`EventHandler<DataObjectCopyingEventArgs>`, throws `InvalidCastException` at the
cast even when its signature appears compatible.

```csharp
using System.Windows;

var payload = new DataObject();
var args = new DataObjectCopyingEventArgs(payload, isDragDrop: false);
DataObjectCopyingEventHandler handler = (sender, e) =>
{
    IDataObject samePayload = e.DataObject;
    e.CancelCommand();
};
```

This example constructs arguments and declares a handler. It does not raise an
event or execute a copying operation.

## Scope and verification

The accepted frozen V1560 fifth strict build completed with zero warnings and
zero errors in 85.96 seconds. The frozen closure contains six modules and 1,103
PDB sources. The V1546 caller compiled against official WindowsDesktop 10.0.13
references and executed against the candidate closure; the focused launcher ran
on actual .NET 10.0.13 with 3 passed, 0 failed, and 0 skipped tests.

Complete declared public/protected metadata matched the official references in
both raw and semantic comparisons, including nullable encodings. Mutation checks
rejected 113 leaf mutations for `DataObjectCopyingEventArgs` and 159 for
`DataObjectCopyingEventHandler`.

Whole-source coverage for `DataObjectCopyingEventArgs.cs` measured 8/8 executable
lines (100%). The report contains 0/0 branches, so branch coverage is N/A.
`DataObjectCopyingEventHandler.cs` is a declaration-only delegate and contributes
no executable coverage denominator. These measurements cover the selected
production source, not the entire assembly.

Accepted evidence is currently retained under `/tmp/recovery-v1560-results/`:
`DataObjectCopyingEventArgs-comparison.json`,
`DataObjectCopyingEventHandler-comparison.json`,
`DataObjectCopyingEventArgsParityV1546-focused-launcher/`, and
`DataObjectCopyingEventArgsParityV1546-whole-source-coverage.json`. The durable root archive and seal are accepted.

This scope describes the event-data contract and protected typed dispatch. It
does not establish an automatic Clipboard pipeline, editor copy commands,
Clipboard writes, drag initiation, or drag-and-drop integration. The
`IsDragDrop` flag and cancellation state alone do not execute those operations.

Durable accepted evidence: [sealed archive](validation/dataobject-events-2026-10-17/evidence.tar.gz), [SHA-256 manifest](validation/dataobject-events-2026-10-17/SHA256SUMS), and [root dossier](validation/dataobject-events-2026-10-17/README.md). Receipts listed above are retained inside the archive under `results/initial/`; `/tmp` paths identify their original execution locations. The independent seal verified the outer archive checksum, every inner checksum, actor/runner/tool binary pins, and all nine selected production-source comparisons.
