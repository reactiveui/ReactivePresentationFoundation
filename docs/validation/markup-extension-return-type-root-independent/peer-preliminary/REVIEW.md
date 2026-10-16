# Preliminary frozen markup attribute peer review

No product correctness blocker found in the frozen 8fa14263 packet. This review does not certify the pending root Nonvirtual/current composition.

The new System.Xaml attribute has the canonical sealed/base/AttributeUsage shape, three constructors, two getter-only properties, oblivious public Type contracts, and exact warning-only obsolete messages on the legacy constructor/property rather than its getter. Nullable readonly private storage accurately represents unset values. Independently sorted complete reference/candidate contract JSON records compare equal without stripping nullable or semantic attributes. The recorded six-family surface has 7,242 unchanged rows and exactly eight additions; its generic unchanged-surface `passed:false` is correctly distinguished from the successful addition-only assertion.

The frozen plain SourceFixture is an explicit-reference Microsoft SDK project, not evidence of RPF SDK admission. The separate SourceSdk imports the real SDK props/targets, links the same physical Calls.cs, pins six closure references, and records before four CS0246 errors versus after zero warnings/errors. Genuine and actual-SDK invalid-usage diagnostics compare byte-for-byte, as do the complete legacy diagnostics including the shared CA1024 helper error and both exact CS0618 messages. The narrow positive legacy-call pragma is shared, not an edited workaround for one implementation.

Portability amendment for root import: SourceSdk currently hardcodes the compiler DLL below /workspace/ReactivePresentationFoundation. Change only that new fixture project to a conditional default:

```xml
<RPFCompilerPath Condition="'$(RPFCompilerPath)' == ''">$(RpfRepositoryRoot)/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll</RPFCompilerPath>
```

Root should continue supplying its explicit full current compiler path, record this sole fixture-project delta, retain unchanged Calls.cs, and rerun actual SDK admission. The frozen worker and its original receipts must remain unchanged.

Independently verified 21 ledgers / 1,667 entries with zero failures, all 166 published paths present, including all 69 historical proof payloads. Source ledger SHA256: 01159a97ad9a7a98ac68fad320280639bb495fa7945cf3631907bb4f9e73285a. Current curated ledger SHA256: 3096657d805ade432ae4a433402f5922f6b5844ef207229d1a87adc34cfe8d7a. Attribute source SHA256: cdfeac4cf02ca06af501d9a2bd1a35b975114e89b221a7894e3584e8f85ff0f1. Two initial guard-location queries used absent artifact-root paths; their discovery receipt is retained, and the actual docs-package ledgers subsequently passed. These were review orchestration errors, not product/proof failures.

The published receipt correctly limits its execution to 8fa: strict SX/PC/facade/PF, genuine/actual SDK/private SX, and unchanged retained actors totaling 317 WB + 1,539 PF + 159 Skia = 2,015, zero failures/skips. Initial metadata-reader setup failures, negative build exits, and shared analyzer error remain visible. Null/default/legacy value behavior is explicitly cleanroom policy rather than native Windows certification.

Only the additive SX trio may overlay root's forthcoming Nonvirtual closure; the old PC/PF/WB/facade products must not overwrite newer assemblies. Actual root 2,030-case replay, current owner/metadata gates, and the adjusted SDK project gate remain pending and require separate receipts. No heavy builds, tests, native execution, or product/Git changes were performed for this review.
