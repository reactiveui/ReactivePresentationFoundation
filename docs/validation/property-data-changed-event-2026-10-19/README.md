# PropertyDataChangedEventArgs validation — 19 October 2026

Status: **ACCEPT** the bounded `System.Windows.Ink.PropertyDataChangedEventArgs` carrier, `PropertyDataChangedEventHandler` delegate, and localized both-null diagnostic in exact pushed technical commit `b2db6483384eac30e8d79e8c52cb7015302c8922`, tree `c09e0f334494914047679f1bd30014434581ce62`, on parent `dafe6b893291c21af4c6203ed3119b4fa87a66ff`. This dossier accompanies the [consumer guide](../../property-data-changed-event.md) and does not widen the technical scope.

## Exact lineage and implementation domain

The reviewed private technical commit is `46cee8616fc0fd84d39e6baa4f16956741cf79b3`, tree `6a7530e0b49e9638e72d047859f89ba83716a82a`, with exact parent `24dea60c73b7a6fd519a875f875f30ef1ccf6428`. It changes 39 text paths. Its 38-row self-excluding manifest verifies every changed postimage other than the manifest itself, and the diff has no whitespace errors, binary payloads, build outputs, packages, coverage files, logs, or tool caches.

The pushed technical commit retains the private commit's exact 32 product, resource, test, caller, and static-receipt postimages while omitting its draft documentation and manifest. This follow-up composes the four navigation overlaps on current main, publishes the guide and dossier, refreshes the technical README and current-base guard, and adds exact overlap/postimage receipts plus a self-excluding [`MANIFEST.sha256`](../../../validation/PropertyDataChangedEventParityV3993/MANIFEST.sha256). The other 30 pushed technical postimages remain byte-identical.

| Technical postimage | SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/Ink/PropertyDataChangedEventArgs.cs` | `41cb9560cc3dca2d28a10bb576638a3efd1429a4954123fd236f9a13a4577c4d` |
| `src/RPF.PresentationCore/Ink/PropertyDataChangedEventArgsResources.cs` | `d64fecf5f8e1634091b5da06c355c2f3aab2cf1133ed1d004632ac1fd1e38070` |
| `tests/RPF.Presentation.Tests/PropertyDataChangedEventArgsTests.cs` | `7470d07189c575b86bc3d3118c394c062d3a801006a999c38c524cb88aac4d4c` |
| `validation/PropertyDataChangedEventParityV3993/FocusedTests/FocusedTests.csproj` | `d1b1878b8d8c9d1c9bbfe491d63cd9ec770130608736bffd541d163773c5c130` |

Default project globs include both product additions and all 14 `.resx` files, so no project-file edit is required. `PropertyDataChangedEventArgs.cs` also declares the delegate in its canonical namespace and physical owner.

## WPF 10.0.13 authority

The source authority is dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The reference assembly supplies declaration authority; the matching runtime assembly supplies selected private layout and compiled-body guidance. Runtime metadata was inspected without executing Windows WPF.

| Authority | SHA-256 |
| --- | --- |
| WPF `PresentationCore/System/Windows/Ink/Events.cs` | `fe94b484d26cf961bbbfd51248a2450c2dcbcd37c1f8b94bb61b03ff4ad3e5e1` |
| WPF neutral `PresentationCore/Resources/Strings.resx` | `7a72f98b7f098b2a9a5264ece7a6f1506e5376216fa93707319075f9a88122af` |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 package | `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` |
| Official reference `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 package | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Official runtime `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |

Reference and runtime identity is `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The retained authority pin also binds all 13 WPF translation files as one SHA-256 manifest.

## Contract, behavior, and localization

The public unsealed carrier inherits `EventArgs`. Its public constructor accepts `(Guid propertyGuid, object newValue, object previousValue)`. The three getter-only public properties return the exact stored values. The object parameters and returns are nullable-oblivious. The public sealed delegate inherits `MulticastDelegate` and has the canonical `Invoke`, `BeginInvoke`, and `EndInvoke` rows with nullable-oblivious sender and payload parameters.

The runtime and candidate agree on three mutable private fields, in order: `_propertyGuid`, `_newValue`, and `_previousValue`. Either object value may independently be null. When both are null, construction throws `ArgumentException(string)` before storing fields; `ParamName` is null. The neutral and 13 translated `CannotBothBeNull` values match the same WPF tag exactly.

## Builds, focused behavior, and coverage

Strict Release owner/focused builds use the repository-pinned .NET SDK, one MSBuild node, analyzers enabled, `TreatWarningsAsErrors=true`, and `ContinuousIntegrationBuild=true`. The retained run and an independent follow-up produce the same result:

| Target | Strict build | Focused execution |
| --- | --- | --- |
| `net8.0` | pass, 0 warnings/errors | 7/7 pass, 0 fail/skip |
| `net9.0` | pass, 0 warnings/errors | 7/7 pass, 0 fail/skip |
| `net10.0` | pass, 0 warnings/errors | 7/7 pass, 0 fail/skip |
| `net11.0` | pass, 0 warnings/errors | 7/7 pass, 0 fail/skip |

The seven cases cover all three permitted null combinations; the rejected both-null combination in the neutral and 13 translated cultures; exact `Guid` and object-reference retention; typed dispatch and nullable-oblivious runtime calls; complete selected carrier metadata and private layout; and the delegate's generated members.

Fresh net10 Cobertura replay confirms the retained selected-source result:

| Product source | Lines | Branch paths |
| --- | ---: | ---: |
| `PropertyDataChangedEventArgs.cs` | 10/10 (100%) | 4/4 (100%) |
| `PropertyDataChangedEventArgsResources.cs` | 3/3 (100%) | 0/0 (N/A) |

Coverage establishes execution of the accepted product sources. It does not establish an event producer or ink pipeline.

## Metadata, IL, mutations, callers, and package

Official reference/runtime and candidate metadata agree on assembly owner, type/base flags, public row sets, signatures, parameter names, nullability state, method attributes and implementation flags, delegate-generated members, and the three-field runtime layout. Constructor and getter opcode/control-flow streams match after metadata/string-token normalization. The constructor retains the same two short branches, three-argument diagnostic formatter call, `ArgumentException(string)` construction, field-store order, and return; each getter is `ldarg.0; ldfld; ret`.

An independent C# Mono.Cecil follow-up repeated those selected comparisons directly against the official 10.0.13 reference and runtime assemblies and compared all 14 candidate diagnostics with the tagged WPF source. Four coherent mutations are rejected: widening the both-null guard, storing the previous value as the new value, returning the new field from `PreviousValue`, and weakening the delegate payload type.

The source-project caller builds with zero warnings and returns `01234567-89ab-cdef-0123-456789abcdef|True|True|True|True` on all four targets. A separate net10 caller compiles only against the official WPF reference owner and produces the same result when hosted against RPF. The package-only caller repeats it on all four targets.

The retained deterministic `RPF.PresentationCore.0.1.0-preview.0.849.nupkg` has SHA-256 `58b4b3aefe7d5b2d5d46878cee3f90022a50bd20f1763029590c7819cbebd37f`. It contains one `PresentationCore.dll` for each target plus 13 satellite assemblies per target. Each product asset byte-matches its retained strict-build actor:

| Target | Product/package `PresentationCore.dll` SHA-256 |
| --- | --- |
| `net8.0` | `8e321fb8d8e544786bdce36c4af1d5f615dac0755a921dcb951126e7919c24e0` |
| `net9.0` | `5186e84ed295e1d1d3d04f1d42f45b5e006f6bb5180b6c029d60ba3a1b39a469` |
| `net10.0` | `60b10ee466a389c6e416c1b23031c571d1200ae30d8ba26a28879ed2b4094b0f` |
| `net11.0` | `2b6603090d1f4db858e6ddbe942db99406671ae68dae7697dad601451973b486` |

The package and replaceable build outputs are not delivered by this documentation overlay.

## Exact-current composition and claim boundary

The private-base-to-current-predecessor interval changes 91 paths. Its only intersections with the private 39-path PropertyDataChanged cohort are `README.md`, `docs/api-parity-worklist.md`, `docs/consumer/README.md`, and `src/RPF.PresentationCore/README.md`. The pushed-technical-to-documentation-base interval is the one-commit, three-path GetPageCompleted technical addition; none of those paths intersects this 11-path overlay. The documentation base is exact commit `3c5d5a20f5794a9afbc175b4b6c0be0e8092f57a`, tree `fd150d56bad6665e0343dea8be4d156907fd1b59`. Final postimages preserve the current keyboard-focus, CalendarDateChanged, plural-printing, MultiBinding, RoutedCommand, and GetPageCompleted work while adding the PropertyDataChanged entries. Exact guards reject a wrong base/current commit, a changed preimage, an unexpected path, a postimage mismatch, or a manifest mismatch.

The evidence accepts construction, direct storage, getters, typed dispatch, exact both-null behavior and localization, selected WPF 10.0.13 metadata/layout/IL, four-target Linux execution, consumer bindings, and package delivery. It does not establish an event owner or producer, custom-property storage, an ink object, stroke or stylus input, routed-event integration, native behavior, Windows execution, performance parity, or complete WPF compatibility. Historical repository-wide API snapshots remain unchanged.
