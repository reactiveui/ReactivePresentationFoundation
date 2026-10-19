# PropertyDataChangedEventArgs parity packet V3993

This compact packet validates `System.Windows.Ink.PropertyDataChangedEventArgs` and `PropertyDataChangedEventHandler` against WPF 10.0.13. The retained technical run was produced on exact base `24dea60c73b7a6fd519a875f875f30ef1ccf6428`; its 32-path technical subset is admitted unchanged in pushed commit `b2db6483384eac30e8d79e8c52cb7015302c8922`, tree `c09e0f334494914047679f1bd30014434581ce62`, on parent `dafe6b893291c21af4c6203ed3119b4fa87a66ff`.

The linked focused test source is the repository test itself. `SourceCaller` proves ordinary project-reference use on `net8.0` through `net11.0`; `PackageCaller` repeats those calls through the packed owner; and `GenuineCaller` compiles only against the official net10 WPF reference assembly before its host binds it to RPF. The temporary metadata/IL and mutation verifiers are intentionally excluded from delivery.

See `authority-pins.json`, `records/results.tsv`, `records/metadata-il.tsv`, `records/package-hashes.tsv`, `records/composition.tsv`, `records/overlap.tsv`, `records/postimages.sha256`, `MUTATIONS.md`, and `MANIFEST.sha256`. The human-readable admission record is [`docs/validation/property-data-changed-event-2026-10-19`](../../docs/validation/property-data-changed-event-2026-10-19/README.md).
