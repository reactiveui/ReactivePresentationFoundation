# Dependency-property nullable compatibility

RPF matches WPF's nullable-oblivious reference declarations on `DependencyProperty` and `DependencyPropertyKey`. Ordinary nullable-enabled WPF code can forward nullable registration/metadata arguments and return the registered validator through these APIs without new compiler warnings. Existing WPF source needs no edits for these declaration boundaries.

This preserves runtime argument validation. A nullable-oblivious signature does not mean that null identifiers, property types, owner types or authorization keys become valid values. Registration, owner metadata, read-only key authorization and value validation keep their existing behavior.

The change covers the ten registration overloads, owner and metadata operations, requested-value validation, reference getters and `UnsetValue`. Both types remain sealed, as in WPF. Public names, overloads, parameter names, CLR slots, bodies, initializers and field storage remain unchanged. Authored private nullable analysis stays enabled; the six compiler-generated property backing fields deliberately follow their public nullable-oblivious property declarations.

The [isolated receipt](validation/dependency-property-nullable-calls/README.md) records genuine WPF compilation, the unchanged actual RPF SDK caller, registration/key runtime observations, exact metadata comparison and implementation-preservation checks. The [current integration](validation/dependency-property-nullable-root/README.md) checks composition with the metadata annotations and preceding property/dispatcher features. Other API gaps, including existing dependency-property converter metadata, are tracked separately; this is a bounded compatibility repair.
