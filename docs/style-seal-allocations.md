# Style sealing allocations

A seal operation now retains small definition graphs and active inheritance paths in GC-tracked inline reference slots. Larger graphs use private lists and reference-identity sets. This removes eager temporary collections while keeping cycle detection, shared-node validation, graph mutation guards, validation order and reverse completion. No per-Style, Setter or FrameworkElement fields or static graph caches were added.

Two fresh alternating process pairs on Linux x64 .NET 10.0.12 measured the same compiled observers with only PresentationFramework.dll changed:

| Operation | Before, managed bytes | After, managed bytes |
| --- | ---: | ---: |
| First seal, one setter |824|328|
| New Border and first style application |4912.408|4416.408|
| Style construction |64|64|
| Setter construction |72|72|
| Style plus one setter construction |264|264|
| Repeated seal / warm effective-width read |0|0|

The remaining first-seal cost is328 bytes. Setter construction remains72bytes, including the8 byte increase introduced by the functional sealing feature. The earlier feature evidence and its824 byte first-seal observation remain intact. These are bounded operation allocations including owned infrastructure, rather than object sizes or a claim that all sealing is allocation-free.

The graph observer additionally measures5/6/32/128 distinct setters and BasedOn depths8/9/32/128, with trigger materialization reported separately. Larger-graph storage still allocates. Raw timings remain available, but these concurrent-machine observations establish no CPU ranking, native-memory result, Windows execution result, or WPF performance parity.

All 1,157 Presentation tests pass, including15 new cases first shown to pass on the unoptimized control. They cover graph sizes around the inline boundary, shared setters and conditions, value-equality overrides, deep cycles and repair, callback reentry, original exception identity, independent nested sealing and retained Freezable side effects. The original cross-thread, lifetime, template and expression rejection regressions remain in the full suite. The unchanged genuine Microsoft-reference fixture and previously compiled shared SDK Page still produce marker43 and width42→84→42. Selected public Style declarations remain byte-identical in the metadata audit.

See [the guarded evidence](validation/style-seal-optimization/README.md) for source/product hashes, actual commands, separate e170 and471b controls, paired observations, retained failures, archived full test reports and independent review. Existing [Style gaps](style-setters.md) remain. Separately, the existing application collector still uses caller-supplied default Style equality sets; derived-style equality tests here establish Seal behavior only.
