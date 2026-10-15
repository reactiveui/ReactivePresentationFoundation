# Independent mutable geometry replay

The orchestrator executed the unchanged WPF-reference fixture against the first strict mutable-geometry runtime based on `7967acdec75a3cea10a4c9688d50054f2a4f1b07`. All nine selected cases returned marker 31. [replay.sh.txt](replay.sh.txt) records the command; [all-observations.json](all-observations.json) records the outcomes. Three live/frozen product sources, 33 runtime files and the genuine fixture were checked before and after execution, with no changes.

The allocation intervals construct or update 8,192 values and record a checksum; both measured zero managed bytes. The separate boxing positive control allocated 393,216 bytes. Each struct occupies 32 managed and marshalled bytes, is sequential and contains no managed references. These observations are Linux x64/.NET 10 results, not measurements of Microsoft WPF or proof of private field order.

[replay-legacy.sh.txt](replay-legacy.sh.txt) independently confirms that the original record-style RPF binary succeeds against its old runtime and that its init-setter and Deconstruct calls both fail against this first candidate. This is retained historical evidence. Review subsequently required preserving Deconstruct as an additive RPF extension because its removal was unnecessary for WPF compatibility; final-candidate results are recorded separately. The ordinary setter ABI necessarily differs from the prior init-only ABI.

Converters, string formatting, culture and floating-point edge semantics remain separately scoped work. This fixture is unchanged; its public-shape checks permit documented additive methods.
