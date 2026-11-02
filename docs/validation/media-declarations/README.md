# Scoped media declaration metadata evidence

On 2026-10-14, the independently authored [metadata utility](../../../tools/MediaDeclarationAudit) compared four types in installed Microsoft WindowsDesktop .NET 10.0.12 reference metadata with actual RPF .NET 10 Release output. It read metadata only, with no WPF execution assembly load, method-body inspection or target invocation. The portable report, summary and provenance preserve the result.

| Type | Reference / RPF declared signatures | Missing declarations | Additional RPF declarations | Inherited interfaces |
| --- | ---: | ---: | ---: | --- |
| MediaElement | 96 / 96 | 1 | 1 | Four missing; one RPF-specific additional interface |
| MediaPlayer | 71 / 74 | 0 | 3 | Names match |
| MediaTimeline | 21 / 21 | 0 | 0 | Names match |
| MediaClock | 8 / 8 | 0 | 0 | Names match |

The declared MediaElement gap is the protected OnCreateAutomationPeer() override returning System.Windows.Automation.Peers.AutomationPeer. Its additional protected declaration is OnPropertyChanged(DependencyPropertyChangedEventArgs args). Four interfaces inherited by the reference type are absent: System.ComponentModel.ISupportInitialize, System.Windows.IFrameworkInputElement, System.Windows.Markup.IQueryAmbient and System.Windows.Media.Animation.IAnimatable. RPF additionally exposes RPF.Presentation.IVisualLayoutClipProvider. These findings identify genuine broader feature gaps; no signature-only automation or interface stubs were added.

MediaPlayer has no missing declared signatures and adds protected FreezeCore, Finalize and GetCurrentValueAsFrozenCore hooks. MediaTimeline and MediaClock have no missing or additional signatures within the audited scope. All four ancestry-name chains and abstract/sealed/accessibility shapes match; portable assembly identities remain distinct and are recorded. Counts include property/event descriptors and accessible accessor methods; the broad inventory's legacy count separately measures distinct accessible method/field names.

The initial audit exposed two MediaTimeline protected override parameter-name differences: GetAsFrozenCore and GetCurrentValueAsFrozenCore must name their argument source to match the public reference declaration. The independently authored named-argument fixture compiled against WPF reference metadata, failed against the old RPF output with two CS1739 diagnostics, then compiled against renamed RPF output. The final metadata audit reports no MediaTimeline signature differences. Member-scoped CA1725/SST1318 explanations preserve the public spelling where it differs from the Freezable base declaration. This is source compilation evidence; WPF implementation was neither read nor executed.

The final input manifest records 175 guarded assemblies: 166 framework references, four WPF references and five RPF output assemblies. A reviewed seven-entry delta records five rebuilt RPF binaries and the two live/gate MediaTimeline source hashes. The 170 Microsoft reference fingerprints remain unchanged. The separately named final-reference-hashes file contains 171 framework/RPF entries; the four WPF hashes are in the full manifest. These counts and file roles are preserved explicitly instead of implying that rebuilt RPF binaries were unchanged.

## Portable publication paths and exact recorded environment

report.json is a path-only publication projection of the executed report. Repository source/publication paths are relative to the repository root. `reference-packs/...` entries identify logical external package locations; those assemblies are not bundled. The projection is documentation, not a runnable input manifest. Its values and declaration results are otherwise unchanged.

`frozen-environment/` contains byte-exact report, execution receipt, original inventory proposal, final guarded input manifest, reviewed guard deltas, named-argument compiler logs and final reference hash record. Those files intentionally retain the execution host's original absolute paths and original hashes. They are historical evidence, not commands or paths to assume on another machine. The public inventory links the portable projection and separately records the actual executed report hash. The tool's snapshot helper generates a new reviewable manifest from supplied local paths; it does not silently rewrite this frozen evidence. Root validated the helper: zero assembly fingerprint changes against the reviewed baseline, successful metadata audit with the same findings, and existing-output rejection with snapshot/review bytes unchanged. Only concise logs/receipt/review evidence are included for this repeat; its full report is not duplicated.

The control inventory remains **185 entries: 47 partial, 138 missing, zero complete**. Only the MediaElement row receives these scoped results. Declaration matches do not establish event behavior, dependency-property defaults, synchronized MediaClock playback, device audio, automation, rendering, platform behavior, performance or WPF parity. Existing media runtime validation remains separately scoped in the [media guide](../../media-controls.md).
