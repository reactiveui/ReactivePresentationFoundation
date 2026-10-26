# Current-layer declared equality

Native WPF 10.0.13 and 11.0.0-rc.3.26522.148 retain a distinct reference-typed current value without calling application equality. RPF previously called `Equals` and lost that value on recoercion. Current-layer preparation now uses the property's declared-type comparer, with the current proposal as receiver.

Selection occurs before metadata coercion. Equal declared strings and value types retain the original base box, which is also the metadata callback's input. Object-declared strings and boxed numbers retain their distinct current identity. Metadata can subsequently replace that layer. A genuine current modifier is exposed by native `ReadLocalValue`, even with a default base source; the tests assert that identity explicitly.

Ten added TUnit cases cover reference/object declarations and scalar box identity with and without metadata coercion. Existing animation, frozen graph, deferred-history, and reentrant publication tests remain in the broad gates. The change adds no public API or dynamic-code requirement.

`validation-summary.json` records the completed builds and tests. `tested-source-hashes.json` identifies the three tested C# files, their matching Windows/Fedora bytes, and normalized Git blobs. Both archive manifests are verified by reading every member back. Native probes are independent C# programs for neutral directories; RPF oracle projects explicitly reference RPF and do not claim the still-missing public value-source API. The archive distinguishes the original failing retention repro from the later matching identity/metadata matrix.

## Coverage and remaining work

The raw report covers all five lines in both current-selection methods. It reports 15/16 branches for the selector and 3/4 for completion; the defensive null-phase path is not exercised by the normal publication caller. The automatic merged report omits multi-condition guard detail and its projection is retained for transparency, not used to claim full branch coverage. The raw report and unchanged-node projection used by MTP are archived without duplicate module reports.

This increment does not establish full WPF or native AOT parity. Preparation and Core notification still make duplicate value comparisons; native comparison timing evidence is retained in [coercion299](../coercion299/README.md). Remaining fallback/physical comparison paths need their own controls. The missing `DependencyPropertyHelper`, template/source ownership, sentinel display, wider API/behavior contracts, and native AOT acceptance remain active in the queue.
