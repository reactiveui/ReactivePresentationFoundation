# Native property-change dispatch controls

Independent C# programs executed against Windows WPF on .NET 10.0.13. These are observations for the next implementation increment; no dispatch correction is claimed here.

- Actual property changes enter the virtual OnPropertyChanged override before metadata callbacks. Calling base dispatches captured metadata; omitting base suppresses it.
- Replaying genuine arguments on a different receiver uses the metadata captured in those arguments, with the new receiver as callback sender. Looking up metadata by receiver type would be incorrect.
- Publicly constructed arguments contain no captured metadata and invoke no metadata callback when passed to base. Default arguments passed to base throw ArgumentException.
- Genuine arguments are not equal to public arguments reconstructed from the same property/old/new values. Struct copies remain equal.
- Repeating the same local A-to-B transition yields equal arguments. A default-to-local A-to-B transition differs from a later local-to-local transition, despite identical property/value identities.
- SetCurrentValue A-to-B arguments differ from ordinary local A-to-B arguments. Derived metadata also distinguishes arguments.

The equality controls establish that captured entry/source/modifier state matters alongside metadata and raw values. The next implementation must preserve genuine state rather than attach only a metadata callback or fabricate source flags.
Additional modifier controls: repeated SetCurrentValue transitions and repeated distinct coercion transitions remain unequal even when both projected old/new values have identical object references and the source/modifier flags are equivalent. Actual accepted modifier identity must therefore remain part of captured argument identity; comparing only projected values plus a flags facade is insufficient.

The readable EqualityLocal.cs copy has trailing whitespace normalized. Exact original bytes remain in ../physical-run291/probe-source-originals.zip with a verified per-member manifest.
