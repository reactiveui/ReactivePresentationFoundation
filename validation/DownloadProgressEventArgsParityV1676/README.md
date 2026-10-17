# DownloadProgressEventArgs parity validation

This bounded leaf adds only public nonsealed `System.Windows.Media.Imaging.DownloadProgressEventArgs : EventArgs`, its internal `DownloadProgressEventArgs(int percentComplete)` constructor and public get-only `Progress`. Construction preserves every integer unchanged. The official XML wording says 1–100, but the pinned implementation performs no range validation. No BitmapSource, event producer, delivery behavior or owner integration is added.

See the [consumer guide](../../docs/download-progress-event-args.md) for the read-only payload contract and a handler example.

## Retained preflight

`Guidance/DownloadProgressEventArgs.cs.txt` and `Guidance/LICENSE.TXT` retain byte-for-byte downloads from dotnet/wpf tag `v10.0.0`:

- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/DownloadProgressEventArgs.cs
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT

`Guidance/SHA256SUMS` records their hashes. `Guidance/official-10.0.13.json` retains unprojected metadata extracted read-only using the existing FullMetadata executable from local genuine WindowsDesktop 10.0.13 PresentationCore. The contract confirms an open public EventArgs class, no public/protected constructor and one get-only int property, without inferred nullable annotations. The internal constructor and unchanged storage behavior are established by pinned source and tested explicitly as standalone construction.

## Fixture structure

GenuineCaller compiles exclusively against genuine WindowsDesktop 10.0.13 references through `OfficialReferenceDirectory`. Its `Read` and `Verify` methods exercise the public getter on supplied arguments; it does not claim public consumer construction. CallerHost and FocusedTests reflect the internal candidate constructor in the explicitly named StandaloneConstruction fixture. They cover int.MinValue, int.MaxValue, -100, -1, 0, 1, 2, 50, 99, 100, 101, complemented values, repeated getter stability, independent object identities and EventArgs base identity. Reflection checks constructor visibility and parameter name, absence of public constructors, open class flags and absence of a setter.

ClosureGuard requires all eight physical candidate assemblies: PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives and AngleSharp. It rejects fallback loads and prints hashes. Root stages that closure. Runtime 10.0.13 is pinned with roll-forward disabled.

Metadata invokes shared FullMetadata without projection. Extract official and candidate `System.Windows.Media.Imaging.DownloadProgressEventArgs` contracts and compare raw equality; retain all public/protected declarations, accessor flags, parameters, attributes and nullable encodings. The comparator must reject every mutated contract leaf. The extractor records its MetadataLoadContext base-definition identity limitation; declared virtual/newslot/final/abstract flags remain represented.

`changed-lines.json` selects the whole new production file. Require at least 98% line and 98% branch coverage across the complete selection, explicitly recording a branchless denominator.

## Accepted verification

The joint [acceptance dossier](../../docs/validation/media-event-payloads-2026-10-17/README.md) retains one shared source-only evidence archive. The final raw full-type comparison passed with 46 rejected leaf mutations. Whole-source line coverage passed at 2/2 executable lines (100%); conditional branches are 0/0 with a null percentage. Accepted source SHA-256: `9CD61FEBCAC532D47A90EF9257A0F31315520D9C328FD76C2116ABD5EBC8C293`.

The first actual combined focused execution passed all 17 cases with no skips on runtime 10.0.13: 12 payload cases (including three physical-closure guards) and five incoming RuntimeXamlServices tests. Three genuine-reference-compiled callers passed against the eight-assembly physical candidate closure. Internal constructor reflection is explicit standalone fixture setup, not a public construction API or event producer. This establishes bounded payload behavior and metadata compatibility, not Windows runtime replay, event delivery or owner integration.

See the [consumer guide](../../docs/download-progress-event-args.md).
