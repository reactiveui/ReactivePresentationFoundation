# Resource value hook validation

This section adds the canonical protected ResourceDictionary.OnGettingValue extension point and carries its cache permission through actual FrameworkElement implicit-style, local DynamicResource and template DynamicResource consumers. It uses public WPF reference declarations, not Microsoft implementation bodies. Windows and macOS runtime behavior is not certified by these Linux checks.

The original genuine-reference fixture DLL `152a4baa3cc6ab0e6c7408a0ef7e8bc5b1db07940d5084be79a8ed58e4a870c0` predates these product edits. Its earlier sealed-parent TypeLoad failure is historical. Both immediate unsealed baseline calls load the correct private framework and return marker 1 with no exception because the hook does not dispatch. Both unchanged calls on the final hook runtime return marker 31. Baseline/final JSON includes actual loaded actor identities and guard evidence.

The first separate genuine-reference measurement actor exposed the existing `MergedDictionaries` return-type ABI mismatch. Its failed genuine binary receipt is retained. The fixed measurement actor `8c081b1c016c9f4354d289662882ff6efaace0a5b92e8e50fdde0ebc13032b78` uses reflection only during collection setup, then identical typed loops on old/new closures. Local lookup and warm DynamicResource reads remain 0 B/op. Depth-12 merged lookup remains 456 B/op because the existing path spills beyond its inline capacity. Supported final direct, cached and volatile hook reads each measure 0 B/op. Absent baseline hook behavior is explicitly unsupported. Raw elapsed ticks are retained, but parallel compilation makes a CPU ranking unjustified.

Worker production build 010 passes strict repository analyzers with zero warnings/errors. The six managed runtime families are frozen as 18 DLL/PDB/XML files; only PresentationFramework changes. Preliminary candidate 007 passed the initial hook probes but failed an independent implicit-style callback-authority probe and was rejected. The final fix reselects explicit Style after implicit-hook callbacks and uses the existing bounded settling mechanism when a later callback replaces or clears local Style. Merely volatile results never request an immediate settle.

The exact final test file compiles in focused actor 005 under the repository's unchanged strict analyzer/package policy with zero warnings/errors, then passes 18/18 cases with zero skips on worker runtime 010. The same actor fails exactly five style-authority cases on rejected 007 and passes its other 13 cases. Full actor 004's single missing-blank-line analyzer failure is preserved; the final focused compile includes the corrected line. Legacy full actor 003 passes 1,452/1,452 cases on runtime 010: 1,439 unchanged existing tests and 13 older hook cases. Those 13 overlap the final 18. The unique worker coverage is therefore 1,457 cases across the two actors. Root integration results are recorded separately below.

The standalone C# example runs actual derived-dictionary/TextBlock DynamicResource behavior, cross-thread raw-storage mutation during the hook (proving callback lock release), weak consumer release while its dictionary stays live, and rejection of a wrong-thread UI read. The example exits 0 with every check true. It does not open a native window or establish visual correctness.

The exact missing/existence/snapshot invocation behavior and the base cache/default policy are documented RPF choices pending native WPF verification. This feature does not claim full ResourceDictionary API parity, full dynamic-resource infrastructure parity, native WPF speed, or complete platform coverage. The subsequent [merged-collection correction](../../resource-dictionary-collections.md) addresses the separate getter ABI defect found during this feature's measurements.

## Root integration

The integrated PresentationFramework build passes the repository's strict analyzers with zero warnings/errors. Its DLL is `ac78cdf8f84d030a1307f5b961cd41549666fc81042c54de49e700b8813a6ef8`; its build metadata differs from the worker's DLL. All 233 PresentationFramework source inputs and the coherent 18-file runtime are guarded. Independent callers were rerun against this actual root product: both unchanged WPF hook entries, implicit-style authority, four later-phase mutations, and direct/merged/ancestor null winners pass.

| Root gate | Result |
| --- | --- |
| Freshly compiled complete Presentation suite, including all 18 final cases | 1,457 passed; zero failures/skips |
| Unchanged SDK actor `97b3432e…` against the root runtime and compiler `64859ba6…` | 390 passed; zero failures/skips |
| Portable SDK sample, dashboard and probe builds | Zero warnings/errors |
| Same shared sample and dashboard compiled against genuine Microsoft WPF references | Zero warnings/errors; compilation only |
| Software-Skia sample and dashboard | Actual consumer-hook dispatch, brush identity, independent dictionaries and palette restoration pass |

The first SDK run passed 389 cases and failed one existing packaging-evaluation case when its child MSBuild process returned 1. The unchanged case passed in isolation. A complete repeat with build servers disabled and two parallel tests passed all 390 cases. These raw runs remain separate; the original failure is retained. No browser implementation or test source was changed. The first sample run lacked its two native rendering dependencies and failed before capture; the corrected staged runtime includes the actual SkiaSharp and HarfBuzz libraries, with identities recorded in `root/consumer-native.sha256`.

The sample records eight consumer requests and 1,436 changed accent pixels; the dashboard records 12 requests and 1,792 changed pixels. Counts are observations, not fixed callback-timing contracts. The dashboard's model edit still changes 934 pixels in each focused content frame on owner thread 1. All four theme captures are byte-identical to the previously published images, so those images are reused. Captures were inspected; these focused checks do not certify the rest of the catalog's rendering or native Windows/macOS behavior.

The `root/` receipts retain build logs, actual process exits, TRX counters, runtime/source guards, independent caller observations and consumer JSON. The Presentation TRX was written beneath its private runtime because that initial command used a relative results path; the counter receipt records its actual location. Subsequent SDK runs used absolute result paths. No actor binaries or required shell/Python workflow are introduced by this evidence.
