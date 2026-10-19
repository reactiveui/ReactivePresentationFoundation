# Resource and package readiness

The carrier introduces no resource keys, RESX entries, localization strings, native assets, configuration, trimming descriptors, or generated schema entries. Its only referenced types, `RecognitionConfidence` and `ApplicationGesture`, already exist in the same owner assembly.

The produced `RPF.PresentationCore` package contains `PresentationCore.dll` for net8.0, net9.0, net10.0, and net11.0. `records/package-validation.txt` proves that each packaged assembly byte-matches the corresponding zero-warning strict-build output. `records/package-contents.txt` preserves the archive inventory.
