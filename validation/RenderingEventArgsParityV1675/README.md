# RenderingEventArgs parity validation

This bounded leaf adds only public nonsealed `System.Windows.Media.RenderingEventArgs : EventArgs` in PresentationCore. Its internal `RenderingEventArgs(TimeSpan renderingTime)` constructor stores the value unchanged; its public get-only `RenderingTime` returns it. There is no public constructor. CompositionTarget, event production and frame scheduling are outside this fixture.

See the [consumer guide](../../docs/rendering-event-args.md) for the receiving-handler example and constructor boundary.

## Retained preflight

`Guidance/RenderingEventArgs.cs.txt` and `Guidance/LICENSE.TXT` are retained byte-for-byte from dotnet/wpf tag `v10.0.0`:

- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/RenderingEventArgs.cs
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT

`Guidance/SHA256SUMS` retains their hashes. Source confirms the internal constructor and unchanged TimeSpan storage. `Guidance/official-10.0.13.json` was extracted read-only from local genuine WindowsDesktop 10.0.13 PresentationCore using the existing FullMetadata executable. Its raw contract confirms the public open EventArgs class, no public/protected constructors and public get-only TimeSpan property, with no invented nullable annotations. The public metadata extractor deliberately excludes internal constructors; the source and explicit candidate reflection checks cover that constructor separately.

## Fixture structure

GenuineCaller compiles against genuine WindowsDesktop 10.0.13 ref/net10.0 via `OfficialReferenceDirectory`. Its public consumer operation directly reads the public getter. Its separately labeled reflection helper invokes the internal constructor to exercise standalone argument construction; this does not claim a public consumer constructor or official event delivery. It tests zero, MinValue, MaxValue, positive and negative single ticks, other signed ticks and day values; exact ticks, EventArgs identity, independent instances and stable repeated payload reads are checked. Candidate reflection also checks the internal constructor access, parameter name/type, class shape and absence of a setter/public constructor.

CallerHost and FocusedTests require the eight physical assemblies through ClosureGuard: PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives and AngleSharp. The guard rejects fallback loads and prints hashes. Root stages the complete actual product closure; no stand-in type or event producer is used. Runtime 10.0.13 is pinned with roll-forward disabled.

Metadata invokes shared FullMetadata without projection. Extract official and candidate `System.Windows.Media.RenderingEventArgs` contracts and compare with raw equality. The comparator retains all public/protected declarations, accessors, flags, parameters, custom attributes and nullable encodings; its leaf mutation guard must reject every mutation. Its recorded MetadataLoadContext base-definition limitation remains explicit.

`changed-lines.json` selects the whole accepted new production file. Require at least 98% line and 98% branch coverage over the whole selection, with an explicit branchless denominator. FocusedTests supplies TUnit coverage entry points for closure, shape, standalone construction and stable payload cases.

## Accepted verification

The joint [acceptance dossier](../../docs/validation/media-event-payloads-2026-10-17/README.md) retains one shared source-only evidence archive. The final raw full-type comparison passed with 46 rejected leaf mutations. Whole-source line coverage passed at 4/4 executable lines (100%); conditional branches are 0/0 with a null percentage. Accepted source SHA-256: `1CB6DE1B5A18A7A32E442892BEED9BB3EA9E412A36CD377D42F077C5B40E6BDC`.

The first actual combined focused execution passed all 17 cases with no skips on runtime 10.0.13: 12 payload cases (including three physical-closure guards) and five incoming RuntimeXamlServices tests. Three genuine-reference-compiled callers passed against the eight-assembly physical candidate closure. Internal constructor reflection is explicit standalone fixture setup, not a public construction API or event producer. This establishes bounded payload behavior and metadata compatibility, not Windows runtime replay, event delivery or owner integration.

See the [consumer guide](../../docs/rendering-event-args.md).
