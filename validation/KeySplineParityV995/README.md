# KeySpline parity harness

Selected APIs: `System.Windows.Media.Animation.KeySpline` and `System.Windows.KeySplineConverter` (the converter is in `System.Windows`). See [usage](../../docs/key-spline.md) and the [retained verification record](../../docs/validation/key-spline-2026-10-17/README.md).

`FocusedTests` contains three TUnit tests: contract behavior, source-authoritative localized diagnostics, and an independent numerical bisection oracle. The numerical test uses seed 995, 200 curves and 50 samples each, 60 bisection steps, and absolute tolerance 0.0031. Shared scenarios cover constructors, setters, no-op notifications, clone/freeze/thread behavior, formatting, converter grammar, descriptors, degenerate solver paths and non-finite values.

`Genuine` compiles shared scenarios against genuine desktop reference assemblies. `CallerHost` loads that already-compiled caller against replacement product assemblies. This verifies reference-compiled call compatibility; the reference DLL is not an executable Windows implementation. `Metadata` compares complete declared public/protected metadata and effective nullability, including scalar mutation controls. `Guidance` retains byte-exact WPF v10.0.0 source and licensed resource XML with provenance and checksums.

`Oracle` is a retained source-guided harness using official implementation bodies and candidate supporting types. It has not been built or run for this verification; its existence supplies no runtime result. Resource XML has no executable line/branch denominator. Coverage measures all four selected C# files, including numeric, token and resource helper paths; reused collection resource code belongs to its existing cohort.

Verification uses a frozen actor and retained source snapshot, not a claim that a build represents the current repository HEAD. Documentation assembly performs no builds or tests.
