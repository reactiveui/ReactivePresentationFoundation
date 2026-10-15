# Dashboard media/viewport composition validation

Local execution date: 2026-10-15. Candidate base: `17fddb580d29804659fcf8bdc169c9741daab2a6`. C# sample, probe and documentation changes only. The original legacy source-only stage and its logs remain untouched.

The actual OperationsDashboard SDK consumer was copied from the candidate sample source and built for portable Linux x64/.NET 10 using local `0.1.0-preview.0.132` packages, compiler SDK `11.0.100-rc.2.26504.105` and runtime `.NET 10.0.12`. Recommended analyzers and warnings as errors passed with zero warnings/errors. Optional browser registration was disabled for this local-feed build; browser source and behavior were not edited or exercised.

`receipt.json` records source, package, runtime, probe and log hashes. Build commands and settings are included there. `logs/sdk-build-final.log`, `logs/probe-build-final.log` and each `*-verified.log` preserve the final execution output. Earlier failed and intermediate logs are retained separately in the same directory, including the original legacy expectation that a later multicast Closed subscriber would run after an earlier subscriber throws.

| Check | Actual boundary and result |
| --- | --- |
| Portable consumer build | Actual generated Dashboard, control library and data service; passed |
| Shared Microsoft WPF API build | Lab source compiled without Rust symbols against genuine net10.0-windows Microsoft WPF references; passed; not executed |
| Full packaged WindowsWpf consumer | Failed in unchanged RichTextRibbon due duplicate portable/Microsoft WPF Thickness references; not repaired or represented as passing |
| Structure | Real prepared 49/97-instance scenes (48/96 towers plus floor), 24 cube vertices, two lights, camera/resource revisions, frozen worker read and rejected mutable read |
| Preparation | 120 warm unchanged public Prepare calls retained the same snapshot; 120 resource-invalidated Prepare calls produced new revisions; actual scoped bytes/timings recorded |
| Bounded scenario | 120 real mutation/layout updates with UI allocation, approximate process allocation and mean/p95/max; no rendering, native completion or FPS in the timing scope |
| Cleanup failure | Genuine public player Changed throws, nine closed-session commands reject reentry, scene/camera/material clear, sample owner reference releases once, first exception identity survives; repeated Close is idempotent |
| Retention | Forced GC confined to noninlined probe: 6/6 owner/lab/source/material/camera/player weak references collected after owner-close with pending worker work |
| Missing engines | Both real media owners report missing-library failures; real viewport adapter reports DllNotFound and returns no frame; actual actors retire to zero, windows unregister, owned providers clear, dispatcher stops |
| Negative cleanup comparison | Same public fixture against a compatibility counterfactual that lets RetireMedia abort later releases; expected nonzero assertion failure; one-line behavior diff preserved |

The hosts in these probes are explicitly instrumented C# `IWindowHost` objects. Each owns a real 64-byte `Marshal.AllocHGlobal` allocation, and both allocations release exactly once. They validate the public Window ownership boundary and are not native minifb/window, media-engine or viewport-engine hosts. No optional historical native engine binary was used.

The local .132 package feed does not contain optional media/viewport engine modules. Native media decoding/playback, geometry pixels, X11 presentation of this lab, hardware graphics, physical audio, Windows/macOS runtime and WPF pixel parity remain unverified for this composition. No new screenshots are published. Managed actor retirement does not establish physical decoder/audio/device thread termination.

Allocation and timing results describe this instrumented workload under concurrent workspace activity. In particular, warm cached Prepare observations do not mean scene construction or mutation/layout is allocation-free. Stress mutation/layout allocates tens to hundreds of MiB in these runs. These are regression diagnostics, not isolated benchmark comparisons or speed/low-memory claims. Earlier runs with different preparation priming are retained and must not be pooled.

Subsequent package-selection investigation verified full WindowsWpf Dashboard compilation using a separately composed dual-target Reactive package, without changing Dashboard/SDK/browser source. See the [package-selection validation](../windowswpf-package-selection/README.md). The original portable-only-feed failure above and its raw log remain unchanged historical evidence. The cleanup counterfactual artifact is stored as old-cleanup-behavior.diff.patch in this final stage; its bytes are unchanged.
