# Document page

`System.Windows.Documents.DocumentPage` holds a page's visual, size, bleed bounds and content bounds. It is a concrete, derivable `IDisposable` class owned by **PresentationCore**, including in genuine WPF 10.0.13 metadata.

The recovered candidate passed exact genuine-runtime metadata comparison and whole-file coverage of 35/35 reported lines and 10/10 branches. Genuine reference metadata comparison **FAILS** on two retained compiler-generated event accessor attributes. Integrated strict build 3060 and all 14 portable focused cases 3063 passed. The pinned shared archive passed independent extraction review 3073; commit/push remain pending. The [validation record](validation/document-page-2026-10-18/README.md) distinguishes recovered evidence from later integrated measurements.

## Constructing a page

`DocumentPage(Visual visual)` stores the supplied visual and initializes its other three backing values to `Size.Empty`, `Rect.Empty` and `Rect.Empty`. A null visual is accepted. `DocumentPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox)` stores all four arguments unchanged; it adds no argument validation or geometry normalization.

All four properties have virtual getters. Their base implementations follow these rules:

| Property | Explicit value | Empty fallback |
| --- | --- | --- |
| `Visual` | Returns the stored reference, including null. | No fallback. |
| `Size` | Returns the stored size unless it equals `Size.Empty`. | With a stored visual, reads `VisualTreeHelper.GetContentBounds(storedVisual).Size`; otherwise returns `Size.Empty`. |
| `BleedBox` | Returns the stored rectangle unless it equals `Rect.Empty`. | Returns `new Rect(Size)`, using the virtual `Size` getter. |
| `ContentBox` | Returns the stored rectangle unless it equals `Rect.Empty`. | Returns `new Rect(Size)`, using the virtual `Size` getter. |

An ordinary zero size or zero rectangle is explicit, distinct from Empty. Each rectangle falls back independently. A visual whose local content bounds start at `(17, 23)` and have dimensions `31 × 47` gives a fallback size of `31 × 47`; the fallback boxes start at `(0, 0)`. Subsequent fallback size reads query current content bounds again.

The size fallback reads the stored visual directly. Overriding `Visual` does not change that choice. Overriding `Size` affects both rectangle fallbacks. Explicit rectangles bypass the virtual size read. With no visual and all Empty values, the base getters return `Size.Empty`, `Rect.Empty` and `Rect.Empty`.

## Subclass helpers and notification

The protected methods `SetVisual(Visual visual)`, `SetSize(Size size)`, `SetBleedBox(Rect bleedBox)` and `SetContentBox(Rect contentBox)` replace their respective fields without validation or notification. Setting Empty restores that property's fallback. These setters and `OnPageDestroyed(EventArgs e)` are nonvirtual.

`PageDestroyed` is an `EventHandler` event. `OnPageDestroyed` forwards the page as sender and the supplied argument unchanged, including null. It checks subscribers and then invokes the event through the canonical separate reads. Normal multicast ordering, duplicate subscriptions and handler exceptions apply; this adds no concurrency guarantee.

## Disposal and Missing

The base virtual `Dispose()` clears the stored visual to null and all three geometry values to Empty, then calls `OnPageDestroyed(EventArgs.Empty)`. Subscribers see that reset state through the base getters. Overridden getters retain their own behavior. Every base disposal call raises the event again while handlers remain subscribed; there is no once-only guard, subscriber clearing or automatic finalization behavior.

A handler exception propagates after the reset. A subclass handler can use protected setters to repopulate state during notification; there is no second reset. Clearing the reference does not dispose or destroy the supplied visual.

`Missing` is a public static readonly field containing one private sealed subclass. It starts with a null visual and Empty geometry. Its `Dispose()` override is empty: direct and `IDisposable` calls preserve the sentinel and never raise `PageDestroyed`. Handlers can still be attached to this shared object, so callers should remove subscriptions they own.

## Evidence and limits

The retained [canonical source](validation/document-page-2026-10-18/authority/DocumentPage.cs) and [MIT license](validation/document-page-2026-10-18/authority/LICENSE.TXT) come from dotnet/wpf v10.0.13 at commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Full genuine reference/runtime and candidate metadata extracts are retained in the dossier's authority directory.

Fourteen focused tests passed against the actual candidate using real `DrawingVisual`, committed `DrawingContext.DrawRectangle` content and actual `VisualTreeHelper`. They cover bounds fallback, virtual getters, protected helpers, event order, repeated disposal, exceptions, repopulation and Missing. The recovered whole-file coverage gate passes at 100% reported lines and branches, including the nested missing-page subclass. Independent source/coverage review had accepted the historical seven-file cohort.

Exact runtime metadata equality retains `CompilerGeneratedAttribute` on both event accessors. Genuine WPF reference metadata omits those two attributes. The historical RPF compiler-reference comparison retained them too and failed; its old compiler-reference artifact was lost, so no current compiler-reference artifact is claimed. Signatures agree. Preserve the field-like event and runtime-faithful attributes.

The genuine managed oracle explicitly skipped DocumentPage because visual/native initialization was outside its reviewed scope. These portable candidate tests establish no genuine DocumentPage behavioral execution, Windows execution, native renderer/font services, printing, paginator integration or full WPF equivalence. Bounds behavior depends on the existing `VisualTreeHelper` implementation.
