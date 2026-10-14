# Viewport runtime validation

Local final validation on Linux passes 148 Skia tests and 20 adapter tests on each of .NET 8, 9, 10 and 11, with zero skipped cases and strict builds. Native host projects also build strictly on each runtime. The final actual managed/native correctness probe passes on .NET 10 using software Vulkan. Presentation/compiler checks and the declared-member audit are recorded separately in [the declaration evidence](../viewport-declarations/README.md).

The two retirement regression tests each fail against the instrumented old handler behavior and pass with the final handlers. Baseline failures are intentional evidence; no assertion was weakened. The receipt records exact input hashes and distinguishes full test logs from bounded build footers. Original complete build-log hashes remain available even though long compiler command lines are omitted here.

These checks establish the recorded Linux behavior, not Windows/macOS execution, hardware rendering, WPF parity or complete compatibility. See [the control guide](../../viewport-controls.md) for supported features and deployment requirements.
