# Input-language change event payloads

> **Status:** `InputLanguageEventArgs`, `InputLanguageChangedEventArgs`, `InputLanguageChangingEventArgs`, and `InputLanguageEventHandler` form a bounded accepted passive `PresentationCore` contract. The payloads and delegate are available; RPF does not currently produce an input-language change event.

The event data records the culture before an input-language change and the culture proposed or selected afterward:

```csharp
using System.Globalization;
using System.Windows.Input;

var previous = CultureInfo.GetCultureInfo("en-US");
var proposed = CultureInfo.GetCultureInfo("fr-FR");
var changing = new InputLanguageChangingEventArgs(proposed, previous);

InputLanguageEventHandler handler = (sender, args) =>
{
    Console.WriteLine($"{args.PreviousLanguage} -> {args.NewLanguage}");
};

handler(this, changing);
changing.Rejected = true;
```

Calling the delegate invokes the registered managed method with the same sender and payload references. Constructing or invoking these types does not read, select, or change an operating-system input language.

## Contract and construction

`InputLanguageEventArgs` is an abstract `EventArgs` base. Its protected constructor stores the exact `CultureInfo` references supplied as `newLanguageId` and `previousLanguageId`; the virtual getter-only `NewLanguage` and `PreviousLanguage` properties return those references. Derived classes may override either getter. The signatures are nullable-oblivious, and the implementation performs no null check, clone, culture lookup, normalization, or equality comparison.

`InputLanguageChangedEventArgs` is a nonsealed concrete carrier with a public two-culture constructor. It adds no members and represents the after-change payload by convention.

`InputLanguageChangingEventArgs` is also nonsealed and uses the same public constructor. Its `Rejected` property starts as `false` and can be changed by a consumer. The property only stores a Boolean decision; setting it does not cancel an operation by itself because this slice has no event producer or change pipeline.

`InputLanguageEventHandler` is the canonical nullable-oblivious `void (object sender, InputLanguageEventArgs e)` delegate. It is owned by `PresentationCore`, as are all three event-data types. The generated delegate constructor and `Invoke`, `BeginInvoke`, and `EndInvoke` methods are runtime implemented and have no managed IL bodies.

## Ownership, delivery, and limits

The four public types ship in `PresentationCore.dll` through `RPF.PresentationCore` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Use the complete matching package graph selected by `ReactiveUI.RPF.Sdk` for ordinary portable applications, or reference `RPF.PresentationCore` directly for a bounded headless consumer.

RPF has no `InputLanguageManager`, public changing or changed event, event registration, dispatcher hook, keyboard-layout service, or native Windows/Linux/macOS input-language bridge. The existing [`IInputLanguageSource`](input-language-source-contract.md) declaration lets a consumer implement a source contract, but it does not own, construct, or dispatch these payloads. This accepted slice supplies no supported framework path that raises either event and no Windows runtime execution result.

The [validation dossier](validation/input-language-event-payloads-2026-10-19/README.md) records the exact WPF 10.0.13 authorities, four-target builds and tests, whole-file coverage, metadata and IL comparison, source/reference/package callers, package delivery, and guarded current-base replay.
