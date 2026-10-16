# Custom Freezable nullable compatibility

RPF matches WPF's nullable-oblivious declarations for Freezable clone returns, clone-core source parameters, child-context helpers, the child Freeze helper and Changed subscriptions. Nullable-enabled custom Freezables can forward their clone-hook inputs to the corresponding base hooks without adding source suppressions.

This declaration repair preserves Freezable's existing clone, child ownership, notification, immutable publication and thread behavior. It does not newly accept invalid null clone sources at runtime. Freezable remains abstract and extensible through its canonical protected constructor and virtual hooks.

The [isolated receipt](validation/freezable-nullable-calls/README.md) records a genuine WPF compiled custom Freezable, its real two-node child graph, unchanged-source RPF SDK compilation and exact metadata/body/storage preservation. The [current integration](validation/freezable-nullable-root/README.md) verifies composition with the property and metadata repairs. Generic expression binding, animation edge cases and the separate base API hook migration remain independent work.
