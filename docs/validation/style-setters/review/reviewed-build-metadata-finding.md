# Reviewed build metadata finding

Independently audited reviewed product SHA-256 `ad45a47e29e359db7f5930152f8793d3b031299012e2be1c22a876d259e49f55`. Detailed report: `reviewed-core-metadata-comparison.json`; underlying PE audit: `candidate-reviewed-build.json`.

Selected narrow-core types, base types, public/protected call signatures, constructors and parameter names matched the pinned actual Microsoft reference. Exact method attributes did not: the three public IsSealed getters on Style, SetterBase and SetterBaseCollection were emitted Final|Virtual|NewSlot because they implicitly implemented internal IStyleSealable. The Microsoft reference getters are nonvirtual. Root requires exact getter flags before approval. The implementation worker has added explicit internal interface implementations, leaving the public getters ordinary; final rebuilt metadata must confirm this. All other IStyleSealable members and implementations were inspected: no other public implicit-interface method was found.

The reviewed build passed runtime gate038 with 1074/1074 tests, zero skipped; gate039 passed unchanged Microsoft-reference fixture marker43 and SDK-generated widths42/84/42. These prove the reviewed pre-getter-flags build, not the pending final rebuild. Initial failed033 remains preserved. Source snapshot after the explicit-interface repair is `getter-flags-source-snapshot.json`.
