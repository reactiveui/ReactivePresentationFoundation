# Resize and packaging event data

`AutoResizedEventArgs` and `PackagingProgressEventArgs` store caller-supplied values. Both are public, unsealed `EventArgs` subclasses with one public constructor and getter-only properties.

| Carrier | Canonical assembly | Constructor | Properties |
| --- | --- | --- | --- |
| `System.Windows.AutoResizedEventArgs` | `PresentationCore` | `AutoResizedEventArgs(Size size)` | `Size Size { get; }` |
| `System.Windows.Xps.Packaging.PackagingProgressEventArgs` | `ReachFramework` | `PackagingProgressEventArgs(PackagingAction action, int numberCompleted)` | `PackagingAction Action { get; }`, `int NumberCompleted { get; }` |

Their companion delegates have these signatures:

```csharp
// System.Windows, PresentationCore
public delegate void AutoResizedEventHandler(object sender, AutoResizedEventArgs e);

// System.Windows.Xps.Packaging, ReachFramework
public delegate void PackagingProgressEventHandler(object sender, PackagingProgressEventArgs e);
```

For example, callers can construct a payload and invoke their own handler:

```csharp
using System;
using System.Windows;
using System.Windows.Xps.Packaging;

var resized = new AutoResizedEventArgs(size: new Size(640, 480));
Size snapshot = resized.Size;
AutoResizedEventHandler onResize = (sender, e) =>
    Console.WriteLine(e.Size);
onResize(new object(), resized);

var progress = new PackagingProgressEventArgs(
    action: PackagingAction.ResourceAdded, numberCompleted: 4);
PackagingProgressEventHandler onProgress = (sender, e) =>
    Console.WriteLine($"{e.Action}: {e.NumberCompleted}");
onProgress(new object(), progress);
```

The resize constructor copies the supplied `Size`, and its getter returns a value copy. Changing the original value or a returned copy does not change the payload. The payload preserves the components of any supplied `Size`; creating or changing the `Size` itself follows that type's rules. The packaging constructor stores the enumeration value and signed integer without validation, including undefined `PackagingAction` values and negative counts; its getters return those stored values.

These types provide event data and callable delegate contracts. They do not produce resize or packaging events, create windows, call native APIs, or run an XPS packaging backend. Caller-invoked handlers do not demonstrate framework event dispatch or genuine Windows behavior.

See the [validation scope and source authority](../validation/simple-event-carriers-2026-10-18/README.md) for the acceptance status and evidence boundary.

## Completion and XPS progress payloads

These three public, unsealed payload classes inherit their completion or progress state from `System.ComponentModel`. Their namespaces and physical assembly owners are:

| Payload and companion delegate | Namespace | Physical assembly owner |
| --- | --- | --- |
| `XpsSerializationCompletedEventArgs`, `XpsSerializationCompletedEventHandler` | `System.Windows.Xps.Serialization` | `ReachFramework` |
| `XpsSerializationProgressChangedEventArgs`, `XpsSerializationProgressChangedEventHandler` | `System.Windows.Xps.Serialization` | `ReachFramework` |
| `WritingCompletedEventArgs`, `WritingCompletedEventHandler` | `System.Windows.Documents.Serialization` | `PresentationFramework` |

The exact public constructors are:

```csharp
public XpsSerializationCompletedEventArgs(bool canceled, object state, Exception exception);
public XpsSerializationProgressChangedEventArgs(
    XpsWritingProgressChangeLevel writingLevel, int pageNumber,
    int progressPercentage, object userToken);
public WritingCompletedEventArgs(bool cancelled, object state, Exception exception);
```

Named arguments use `canceled` for XPS completion and `cancelled` for writing completion. All reference parameters preserve the genuine WPF API's oblivious nullability; `state`, `userToken` and `exception` can be null.

Both completion classes derive from `AsyncCompletedEventArgs` and add no properties. They pass the exception, cancellation flag and state to the BCL base constructor. Read the inherited getter-only `Error`, `Cancelled` and `UserState` properties for those values. `Error` and `UserState` retain the supplied object identities, including null. An error and cancellation can coexist, and these inherited property getters remain readable in either condition. Construction and reading these properties do not throw the supplied error or a cancellation exception. Neither completion class adds a result getter that calls the protected BCL `RaiseExceptionIfNecessary` method.

The progress class derives from `ProgressChangedEventArgs`. Its own getter-only `XpsWritingProgressChangeLevel WritingLevel` and `int PageNumber` return the supplied values. Its inherited getter-only `int ProgressPercentage` and `object UserState` return `progressPercentage` and `userToken`. There is no range validation or clamping: negative page numbers, percentages below zero or above 100, the full signed integer range and undefined writing-level enum values are preserved. State is a retained object reference, not a deep copy, so later changes to the referenced object remain visible.

Their delegates return `void` with these exact parameters:

```csharp
public delegate void XpsSerializationCompletedEventHandler(object sender, XpsSerializationCompletedEventArgs e);
public delegate void XpsSerializationProgressChangedEventHandler(object sender, XpsSerializationProgressChangedEventArgs e);
public delegate void WritingCompletedEventHandler(object sender, WritingCompletedEventArgs e);
```

For example, callers can create payloads and invoke their own callbacks:

```csharp
using System;
using System.Windows.Documents.Serialization;
using System.Windows.Xps.Serialization;

object state = new object();
var completed = new XpsSerializationCompletedEventArgs(
    canceled: true, state: state, exception: null);
XpsSerializationCompletedEventHandler onCompleted = (sender, e) =>
    Console.WriteLine($"Cancelled: {e.Cancelled}, error: {e.Error}");
onCompleted(null, completed);

var progress = new XpsSerializationProgressChangedEventArgs(
    writingLevel: (XpsWritingProgressChangeLevel)123,
    pageNumber: -1, progressPercentage: 120, userToken: state);
XpsSerializationProgressChangedEventHandler onProgress = (sender, e) =>
    Console.WriteLine($"Page {e.PageNumber}: {e.ProgressPercentage}%");
onProgress(null, progress);

var written = new WritingCompletedEventArgs(
    cancelled: false, state: state, exception: null);
WritingCompletedEventHandler onWritten = (sender, e) =>
    Console.WriteLine(e.UserState);
onWritten(null, written);
```

These are pure managed payloads and caller-invoked callbacks. They do not start writing or serialization, produce events, implement framework dispatch, or supply a writer, PrintTicket pipeline or backend. See the separate [BCL payload validation packet](../validation/bcl-passive-event-payloads-2026-10-18/README.md) for the current acceptance status and pinned source authority; results for the resize and packaging types above do not establish acceptance for these additional types.
## Writing cancellation and progress payloads

`WritingCancelledEventArgs`, `WritingProgressChangedEventArgs` and their companion delegates belong to `System.Windows.Documents.Serialization` in physical `PresentationFramework`. Both payload classes are public and unsealed. Their public constructors and delegates are:

```csharp
public WritingCancelledEventArgs(Exception exception);
public WritingProgressChangedEventArgs(
    WritingProgressChangeLevel writingLevel, int number,
    int progressPercentage, object state);
public delegate void WritingCancelledEventHandler(object sender, WritingCancelledEventArgs e);
public delegate void WritingProgressChangedEventHandler(object sender, WritingProgressChangedEventArgs e);
```

The reference parameters retain genuine WPF's oblivious nullability. The cancellation payload derives directly from `EventArgs`. Its getter-only `Exception Error` returns the supplied exception reference, including null. Reading `Error` does not throw that exception. This class has no `Cancelled` or `UserState` property and does not inherit the BCL completion contract described above.

The progress payload derives from the real BCL `ProgressChangedEventArgs`. Its own getter-only `WritingProgressChangeLevel WritingLevel` and `int Number` return the supplied level and sequence number. Inherited `int ProgressPercentage` and `object UserState` return the percentage and state passed unchanged to the BCL constructor. No validation or clamping is added: undefined enum values, negative sequence numbers and percentages outside 0–100, including the full signed integer range, are preserved. `Number` is this type's property; the XPS progress payload above calls its corresponding value `PageNumber`. State retains object identity, including null, and later mutations of a referenced object remain visible.

For example, callers can create these payloads and invoke their own handlers:

```csharp
using System;
using System.Windows.Documents.Serialization;

var error = new InvalidOperationException("Writing stopped");
var cancelled = new WritingCancelledEventArgs(exception: error);
WritingCancelledEventHandler onCancelled = (sender, e) =>
    Console.WriteLine(e.Error);
onCancelled(null, cancelled);

object state = new object();
var progress = new WritingProgressChangedEventArgs(
    writingLevel: (WritingProgressChangeLevel)123,
    number: -1, progressPercentage: 120, state: state);
WritingProgressChangedEventHandler onProgress = (sender, e) =>
    Console.WriteLine($"Item {e.Number}: {e.ProgressPercentage}%");
onProgress(null, progress);
```

These contracts carry data and support caller-invoked callbacks. They do not start a writing operation, produce cancellation or progress events, implement framework dispatch, or provide a serializer, writer, PrintTicket pipeline or backend. Root approved these four contracts within the recorded managed test and metadata scope, subject to final packet checks in the separate [writing payload validation dossier](../validation/writing-cancellation-progress-2026-10-18/README.md); earlier payload results do not satisfy their gates.
