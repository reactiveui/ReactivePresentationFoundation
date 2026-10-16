# XamlBackgroundReader parity evidence

This folder contains the public-call oracle inputs and frozen outputs for the `System.Xaml.XamlBackgroundReader` implementation. It records the managed contract and the provenance of the observations; it is not a general WPF parser or cross-platform threading claim.

## Evidence

The original genuine caller covers 25 scenarios. Supplemental genuine callers add 10 V2 cases and 12 V3 cases, for 47 distinct observed behaviors. Frozen caller assemblies, symbols, source/input hashes, genuine runtime identity, and output records are retained under `records/`. The three caller generations use the genuine WindowsDesktop 10.0.12 `System.Xaml` runtime on Linux .NET 10.0.12 with ReadyToRun disabled. The 10.0.13 reference assemblies are used only for canonical metadata extraction, never execution.

The reader implementation was compared through the full pipeline against the genuine `System.Xaml.dll`. Root review v82 is accepted and recorded at `../XamlPipelineParity/records/root-review-v82/`: all six focused tests passed, covering 166 genuine observations (119 node-pipeline rows and 47 background-reader rows: 25 original, 10 V2 and 12 V3). Seven newly covered files reached 100% line coverage (253/253) and 97/97 branches in one unfiltered actual-DLL report. The background-reader file reached 110/110 lines and 52/52 branches. The run exited 0 without timeout; source paths, post-run restoration, inventory and manifest checks passed. The actual actor `System.Xaml.dll` SHA256 is `16fcb384bdf3076389bf8f677d031cbe9262d2c3e977e79d7539633d706c792a`, MVID `bdfc5425-6334-4673-8e4e-94fce3862f98`.

## Observed contract

- Construction requires a non-null `XamlReader`, non-null schema context, and `IXamlLineInfo`; a missing interface produces `InvalidCastException`. The source is not owned or disposed by the background reader.
- The worker starts only when `StartThread` is called. The default thread name is `XAML reader thread`; supplied null and empty names are preserved. The worker is foreground, and a second start throws `InvalidOperationException`.
- A 64-node bounded queue transfers snapshots. The worker waits when full, and `Close` clears buffered nodes and wakes a producer blocked on capacity. Closing does not wait for a source read already in progress.
- A consumer calling `Read` before worker start waits. In the genuine bounded observation, closing did not release this existing wait within a three-second watchdog. That case ran on a background thread, and the observation is a bounded liveness result rather than proof of an indefinite wait.
- `HasLineInfo` is cached publicly, while worker capture separately queries the source flag. Getter failures publish coordinates only as a complete pair; node/payload failures publish the coordinates captured for that node before the error reaches the consumer.
- `None` nodes are skipped, but their coordinates are published. Unknown node kinds throw `NotImplementedException` once, then the stream reaches EOF. Source errors are delivered after earlier nodes and only once. Final coordinates remain readable after EOF.

Detailed V3 scenarios and limits are in [the V3 findings](records/supplement-v3/FINDINGS.md). Original provenance and scenario details are in [the provenance record](records/provenance.json). Hash manifests beside the frozen callers pin inputs and evidence.

## Scope

These observations establish managed behavior for controlled custom readers under the recorded runtime. They do not establish native Windows handle behavior, WPF parsing or rendering, dispatcher, COM or STA behavior, arbitrary concurrent actors, or scheduling guarantees beyond the bounded watchdog observations. The source reader's own blocking call cannot be interrupted by this wrapper.

The product's current implementation is [XamlBackgroundReader.cs](../../src/RPF.System.Xaml/XamlBackgroundReader.cs), copyright 2019–2026 Chris Pulman and contributors under the repository's [MIT license](../../LICENSE). Behavioral provenance comes from the three retained genuine frozen callers and their source/input hash pins, not private Microsoft implementation inspection. The accepted actual-DLL pipeline receipt is `../XamlPipelineParity/records/root-review-v82/`; it records source/runtime bindings, source restoration and the complete runner inventory.
