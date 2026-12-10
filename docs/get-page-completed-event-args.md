# Get-page-completed event data

> **Status:** `System.Windows.Documents.GetPageCompletedEventArgs` and `GetPageCompletedEventHandler` form a bounded accepted passive completion contract in physical `PresentationCore`. The payload stores one document-page result, its signed page number, and the inherited asynchronous completion state. RPF does not currently provide a paginator request producer, completion event, page-generation engine, or document-layout pipeline for this contract.

Construct the carrier directly when consumer-owned code needs the WPF-compatible result shape:

```csharp
using System.Windows.Documents;

var page = new DocumentPage(null!);
var state = new object();
var completion = new GetPageCompletedEventArgs(
    page,
    pageNumber: 12,
    error: null!,
    cancelled: false,
    userState: state);

GetPageCompletedEventHandler handler = (_, e) =>
    Console.WriteLine($"Completed page {e.PageNumber}: {ReferenceEquals(page, e.DocumentPage)}");

handler(state, completion);
```

This invokes a consumer-owned delegate directly. Constructing the payload does not queue work, generate a page, or raise an event.

## Stored result and completion gate

The public class is unsealed and derives from `System.ComponentModel.AsyncCompletedEventArgs`. Its only constructor stores the exact `DocumentPage` reference and `Int32` page number supplied by the caller, then passes `error`, `cancelled`, and `userState` to the base constructor. It accepts a null page at runtime, `DocumentPage.Missing`, every signed page-number value from `Int32.MinValue` through `Int32.MaxValue`, and a null user state. It performs no page lookup, range check, clamping, normalization, copy, or layout work.

`DocumentPage` and `PageNumber` are getter-only results. Both call the inherited `RaiseExceptionIfNecessary()` on every read before returning their stored values:

| Completion state | Result getter behavior |
| --- | --- |
| `error` is nonnull | Throws `TargetInvocationException`; its `InnerException` is the exact supplied error. This takes precedence when `cancelled` is also `true`. |
| `error` is null and `cancelled` is `true` | Throws `InvalidOperationException` using the platform BCL completion gate. |
| `error` is null and `cancelled` is `false` | Returns the exact stored page reference or signed page number. |

Repeated reads preserve the same outcome. Inherited `Error`, `Cancelled`, and `UserState` remain available, so code can inspect completion state before reading either guarded result. Derived event-argument classes retain the same base behavior unless they add their own members.

## Typed handler

`GetPageCompletedEventHandler` is a public delegate with the signature `void (object sender, GetPageCompletedEventArgs e)`. Direct invocation passes the supplied sender and payload references unchanged, including null references and derived payload instances. Combination, invocation order, and removal follow ordinary multicast-delegate rules. The delegate performs no validation and does not read the guarded results on its own.

## Ownership, delivery, and limits

Both public types are physically owned by `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. RPF delivers them in `RPF.PresentationCore` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Portable applications should normally select the complete matching package graph through `ReactiveUI.RPF.Sdk`; a bounded headless consumer may reference `RPF.PresentationCore` directly.

This slice supplies the passive carrier and typed managed callback only. It does not add `DocumentPaginator`, `GetPageAsync`, a `GetPageCompleted` event, request cancellation, page generation or caching, pagination invalidation, document layout, UI-thread dispatch, native printing, Windows runtime execution, or equivalent Linux/macOS document rendering behavior.

The [dated validation dossier](validation/get-page-completed-event-args-2026-10-19/README.md) records the WPF 10.0.13 source/reference/runtime authority, exact owner and metadata checks, strict four-target builds, focused behavior, production-line coverage, caller and package delivery checks, mutation controls, and guarded exact-current composition.
