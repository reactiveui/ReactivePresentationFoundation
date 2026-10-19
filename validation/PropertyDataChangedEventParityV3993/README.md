# PropertyDataChangedEventArgs parity packet V3993

This compact packet validates `System.Windows.Ink.PropertyDataChangedEventArgs` and `PropertyDataChangedEventHandler` against WPF 10.0.13 on exact RPF base `24dea60c73b7a6fd519a875f875f30ef1ccf6428`.

The linked focused test source is the repository test itself. `SourceCaller` proves ordinary project-reference use on `net8.0` through `net11.0`; `PackageCaller` repeats those calls through the packed owner; and `GenuineCaller` compiles only against the official net10 WPF reference assembly before its host binds it to RPF. The temporary metadata/IL and mutation verifiers are intentionally excluded from delivery.

See `authority-pins.json`, `records/results.tsv`, `records/metadata-il.tsv`, `records/package-hashes.tsv`, `MUTATIONS.md`, and `MANIFEST.sha256`. The human-readable admission record is [`docs/validation/property-data-changed-event-2026-10-19`](../../docs/validation/property-data-changed-event-2026-10-19/README.md).
