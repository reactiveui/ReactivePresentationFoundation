# XamlSourceInfo compiler metadata — 23 October 2026

The pinned official runtime and the admitted optimized RPF carrier have one `CompilerGenerated` attribute per private backing field. With SDK 11.0.100-rc.2.26504.105 targeting net10.0, an isolated compilation of the same auto-property carrier emits an additional `DebuggerBrowsable(Never)` in Debug and only `CompilerGenerated` in Release. The three field dumps record those results, and `pinned-official-runtime.txt` is the previously captured genuine WPF runtime metadata.

The test now permits that exact second private-field marker only when the loaded PresentationCore assembly reports disabled JIT optimization. It still checks the marker's type, enum argument, absence of named arguments and ordering; public type/property/accessor/constructor/parameter checks are unchanged. No product source was changed.

`CompilerCarrier.cs` is an isolated net10.0 library fixture; compile it with the same SDK in Debug and Release. `Probe.cs` is a standalone net10.0 executable taking the resulting DLL path and dumping the three fields. Final unit-test results and build output are retained here. This acknowledges build-specific private debug metadata rather than claiming identical private metadata across build configurations.
