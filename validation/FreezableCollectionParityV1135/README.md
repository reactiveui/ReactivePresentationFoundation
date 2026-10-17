# FreezableCollection parity harness

The [sealed validation record](../../docs/validation/freezable-collection-2026-10-17/README.md) identifies the latest accepted actor, coverage, metadata, and historical failures. The [user guide](../../docs/freezable-collection.md) describes observable behavior.

`Metadata` compares complete declared public/protected records against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 metadata, including raw equality and leaf-mutation rejection controls. `Genuine` compiles its caller against the official reference contract; `CallerHost` invokes that caller against the candidate actor. `FocusedTests` contains the original 13 collection cases plus two context propagation cases and clone-source mutation contracts used by the combined focused runner. Candidate.props supplies producer paths; builds require the matching candidate dependencies and repository SDK/package setup. Keep the reference compilation and candidate execution stages distinct.

The latest actual execution is the v1241 combined run, 98 passing cases including 15 collection cases. The official-reference-compiled caller also passed against the explicit v1241 actor. Collection coverage is 203/203 reported executable lines and 55/56 branches (98.2142857143%). The generic collection and nested enumerator metadata compare raw-equal, with 617 and 73 negative controls rejected respectively. Prior v1219 failures, v1226 partial coverage, and v1238 broader-suite failures remain historical evidence. See the record for provenance and limits.

`Guidance` retains exact official v10.0.0 source/license bytes and hashes; it is source guidance, not runtime evidence. Re-run comparisons and behavior against a new actor before extending acceptance to changed sources or binaries.
