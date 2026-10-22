# DrawingContext facade validation — 22 October 2026

The abstract DispatcherObject facade, internal constructor, canonical abstract
drawing slots, explicit IDisposable implementation, DisposeCore and verification
hook now match the supported WPF declarations. RPF recording conveniences live
in RPF.Presentation.DrawingRecorder and extensions. See the
[migration guide](../../drawing-context-facade.md).

[The raw declared-surface report](declared-surface.json) compares the built
net10.0 candidate with Microsoft.WindowsDesktop.App.Ref 10.0.13 using the adjacent
C# metadata auditor. DrawingContext has zero extra rows and ten missing drawing
operations. Its implemented declarations no longer require abstract-flag
normalization. DrawingVisual's separate hierarchy and hit-test differences remain
in the same report; this is not a complete-type certification.

The identical ordinary caller embedded in SourceAudit.cs compiles successfully
against both reference sets. It obtains contexts from RenderOpen/Open, draws via
the canonical base type and uses ordinary using statements. Reproduce the auditor
by copying SourceAudit.cs and its project into an isolated temporary directory
(outside the product build imports), building with the .NET 11 SDK, and passing
the framework reference directory, candidate assembly path list, WPF reference
assembly path list and type-name list as its four arguments.

The comparison includes declared accessible symbols, parameter names/order,
defaults, type hierarchy and explicit interface declarations. Most attributes,
recursive annotations, physical assembly identity and runtime/native equivalence
remain outside its scope. Historical inventory totals are unchanged.

All 277 selected Linux net10.0 cases pass: 146 managed presentation cases, 90 Skia
playback cases, 37 SDK-generated content caller cases and four mixed media
transaction cases. The four corresponding builds pass with zero warnings/errors.
The new focused tests check declaration shape, recorder publication, null formatted
text, closed-context rejection and foreign-thread rejection without closing an
owner's transaction. Per-class counts and logs accompany this receipt.

The existing lifecycle fixture now rejects drawing after a failed publication
closes the transaction, while checking disposal does not publish twice. The mixed
media fixture constructs its foreign pen graph on its owner thread, and checks
one notification per observed brush/pen identity under current Freezable graph
propagation. These checks preserve rollback, observer retirement and replay identity.

The disposal analyzer suppressions preserve WPF's explicit IDisposable/DisposeCore
contract. The RPF convenience Dispose delegates to that same implementation.
No analyzer suppression excuses an ordinary implementation diagnostic.
