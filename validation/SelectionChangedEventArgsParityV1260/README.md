# SelectionChangedEventArgs parity harness

Status: accepted recovery-v1271 cohort, .NET 10 only. The [sealed dossier](../../docs/validation/selection-changed-event-args-2026-10-17/README.md) retains receipts, hashes, complete six-module PDB/source proof (1,051 documents), frozen harness and historical failures. This corrects an existing generated API and migrates its class/delegate out of `schema/selection-events.cs.template` and `schema/wpf-events.json`.

## Payload and scope

The two product files define `SelectionChangedEventArgs` and its typed
`SelectionChangedEventHandler` delegate. The constructor checks `id`,
`removedItems`, then `addedItems` for null and copies the two input `IList`s into
independent `object[]` arrays. Copies are shallow and preserve ordering, nulls,
duplicates, and referenced-object identity. The returned `IList`s are stable,
fixed-size, writable arrays: index replacement is allowed; resizing is not.

The protected override casts to `SelectionChangedEventHandler` and invokes the
delegate with the supplied target and the same arguments instance. Normal
multicast ordering and exception propagation apply, including stopping at a
throwing handler. Inherited `RoutedEventArgs` state remains available. This
independent payload scope omits the canonical internal Selector/ItemsControl
constructor and item-info properties and makes no selection-control integration
claim. See the [API guide](../../docs/selection-changed-event-args.md).

## Accepted verification

GenuineCaller compiles solely against official WindowsDesktop 10.0.13 references. CallerHost executes that unchanged caller against the six physical candidate assemblies required by Directory.Build.targets and ClosureGuard. FocusedTests uses TUnit and exercises the official-compiled constructor, inherited state, item snapshots, fixed-size writable arrays, null validation and protected override via a legitimate derived probe. No Microsoft WPF execution is used or claimed.

Metadata extracts complete declared public/protected metadata using MetadataLoadContext only. Extract and compare BOTH System.Windows.Controls.SelectionChangedEventArgs and System.Windows.Controls.SelectionChangedEventHandler from official and candidate PresentationFramework.dll. It reports raw and semantic parity and rejects every leaf mutation; only nullable attribute encoding is normalized, with effective nullability retained. Run whitespace (must pass), protected, nullable, flags, parameter and return controls (must fail).

Build GenuineCaller before CallerHost/FocusedTests; provide CandidateDir containing PresentationFramework.dll, PresentationCore.dll, WindowsBase.dll, RPF.WindowsBase.dll, RPF.Core.dll and System.Xaml.dll. OfficialReferenceDirectory defaults to /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0. Reference-pack fallback for a candidate actor is forbidden.

The bounded launcher passed four tests with no failures, timeout or launcher error; the official-compiled caller passed against the physical six-assembly closure. The accepted coverage manifest selects the entire executable payload file: 15/15 lines (100%), zero reported branches (N/A). The separate delegate file is metadata-only and has no executable sequence points; coverage is N/A, not an omitted executable denominator. The retained coverage scope preparation source records that distinction. The class metadata comparison passed raw and semantic equality and rejected 141 actual leaf mutations; the separately extracted complete delegate declaration also passed both comparisons and rejected 143 actual leaf mutations. Strict framework third build and facade net10 build each reported zero warnings/errors. Other target frameworks, Windows runtime replay, full Selector integration and clean-main builds are outside this acceptance.

Guidance retains the FULL v10.0.0 canonical source (including delegate), license, provenance and SHA-256 hashes. Canonical collections are copied object arrays: fixed-size and writable through IList indexers. The source's internal Selector/ItemsControl-dependent constructor/properties are outside this independent public API scope.
