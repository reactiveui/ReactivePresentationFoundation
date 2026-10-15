# Shared logical Content consumers

Fresh shared C#/XAML callers compile with Microsoft WPF and the actual Portable SDK pipeline. The final Portable closures contain all 18 frozen DLL/PDB/XML files from the six-family final026 product release. Product, changed-source, consumer, CLI, actor, runtime and native-input inventories passed before/after checks; no binary is included here.

The sample verifies a real base `OnContentChanged` call, committed Content identity, logical Parent, one logical child, visual ancestry and positive layout. Its fourth view uses a real XAML ControlTemplate/ContentPresenter. `ContentPreparedBeforeMeasure=true` records successful context/resource/logical-ownership checks before requested Measure. The corrected shared sample passed Microsoft Page/BAML compilation with zero warnings/errors in 10.58 seconds; the unchanged dashboard sources passed in 6.91 seconds, using reference pack 10.0.13.

Final Portable sample/dashboard/probe/instrumented sample builds passed with zero warnings/errors (7.87/6.60/9.40/8.46 seconds). All three actual runtime processes exited 0. Sample/native captures are 720×720 and byte-identical. The real dashboard model's single owner-thread notification changed 934 pixels in each focused frame. Native generated startup used the actual Rust window host, became visible/loaded, closed once, became invisible/unloaded and reached actual dispatcher shutdown completion. Owner, tick, close and final callback thread IDs were all 1; supervisor elapsed time was 617 ms with no failure or deadline expiry.

`lookup-negative-and-correction.txt` preserves the initial final018 sample failure, public-API diagnostic caller/output and approved one-line helper correction. The diagnostic showed correct logical Parent, enumeration, hook count, context, resource identity and bound text before Measure, with no visual parent for templated content. Window.FindName could not reach that content until it joined the visual tree, causing the original stored verification to fail. The corrected helper reads the actual Content property and retains every ownership assertion. Final execution uses final026 products; this is not a matched final018 before/after replay. The separate unmaterialized-content namescope limitation remains.

Files:

- Seven actual PNGs: sample, native, full dashboard and both focused before/after pairs.
- Four final JSON receipts, including actual native actor paths/hashes/ALC identities and bounded supervisor status.
- `strict-builds-and-commands.txt`: actual commands, full strict build logs, exit statuses and raw native streams, archived as text.
- `inputs-and-guards.txt`: exact input inventories and final verification receipts, including preserved prior runtime/results guards.
- `copy-provenance.json`: source paths, byte counts and hashes for every copied or concatenated record; original source chunks are unchanged between labelled separators.
- `manifest.sha256`: hashes of the other 16 package files.

Native instrumentation is a separately compiled observer variant retaining the same App/Page and actual generated startup. Images use Linux software Skia. Microsoft WPF runtime execution, native callback order and Microsoft pixel parity were not tested. The new frames were visually reviewed; existing theme/rendering limits elsewhere in the full catalog are outside these focused checks.
