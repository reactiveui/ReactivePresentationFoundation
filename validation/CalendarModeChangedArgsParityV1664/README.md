# CalendarModeChangedEventArgs parity validation

This bounded leaf adds only the open public `System.Windows.Controls.CalendarModeChangedEventArgs : RoutedEventArgs` class, its two-enum constructor and public get-only `OldMode` and `NewMode` properties. Values are preserved without validation, including equal and undefined values. No event handler override is declared. Calendar control behavior and event delivery are outside this fixture.

## Retained preflight

`Guidance/CalendarModeChangedEventArgs.cs.txt` and `Guidance/LICENSE.TXT` are downloaded byte-for-byte from dotnet/wpf tag `v10.0.0`:

- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/CalendarModeChangedEventArgs.cs
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT

`Guidance/SHA256SUMS` retains their hashes. The official source uses private setters; its public reference surface exposes getters only. `Guidance/official-10.0.13.json` retains raw metadata extracted read-only from the local genuine `Microsoft.WindowsDesktop.App.Ref` 10.0.13 assembly with the existing FullMetadata executable. It confirms the public open class, RoutedEventArgs base, constructor parameter names/order/types, getters and absence of declared protected dispatch methods. No nullable annotation was inferred: the extraction records value-type NotNull parameters/returns, Unknown property write nullability and empty nullable attribute lists.

## Fixture structure

GenuineCaller must compile against genuine WindowsDesktop 10.0.13 ref/net10.0 using `OfficialReferenceDirectory`. The same compiled caller is executed against the physical candidate closure by CallerHost and invoked by FocusedTests. Its checks cover all nine defined old/new combinations, defined and undefined equal values, both integer extremes and other undefined enum values, inherited default state, inherited RoutedEvent/Source/Handled mutations, payload stability after those mutations, and derivation from the open class.

CallerHost and FocusedTests require eight physical assemblies through ClosureGuard: PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives and AngleSharp. The guard rejects fallback loads and prints hashes. Root stages the complete closure. Runtime 10.0.13 is pinned with roll-forward disabled.

Metadata invokes shared FullMetadata without projection. Extract official and candidate `System.Windows.Controls.CalendarModeChangedEventArgs` contracts, then compare them with raw equality. The comparator retains all public/protected declarations, accessor flags, parameters, custom attributes and nullable encodings, and rejects every leaf mutation. The existing extractor explicitly records that MetadataLoadContext cannot obtain base-definition identity; virtual/newslot/final/abstract flags are retained.

`changed-lines.json` selects the complete new production file. Require at least 98% line and 98% branch coverage across that whole selection. A branchless denominator must be recorded explicitly by the coverage gate.

## Accepted verification

The joint [acceptance dossier](../../docs/validation/media-event-payloads-2026-10-17/README.md) retains one shared source-only evidence archive. The final raw full-type comparison passed with 117 rejected leaf mutations. Whole-source line coverage passed at 6/6 executable lines (100%); conditional branches are 0/0 with a null percentage. Accepted source SHA-256: `B40E2CA2A478A88EAFD4C8E5B5AC805EDBADE7E1F22DB620FFD0599C97AD4BAE`.

The first actual combined focused execution passed all 17 cases with no skips on runtime 10.0.13: 12 payload cases (including three physical-closure guards) and five incoming RuntimeXamlServices tests. Three genuine-reference-compiled callers passed against the eight-assembly physical candidate closure. Internal constructor reflection is explicit standalone fixture setup, not a public construction API or event producer. This establishes bounded payload behavior and metadata compatibility, not Windows runtime replay, event delivery or owner integration.

See the [consumer guide](../../docs/calendar-mode-changed-event-args.md).
