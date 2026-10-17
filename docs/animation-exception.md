# Animation exception

`System.Windows.Media.Animation.AnimationException` is a sealed `SystemException` with no public constructors. Its `Clock`, `Property` and `Target` properties preserve the exact objects involved in a live animation update failure; `InnerException` preserves the original exception.

The foundation wraps failures only around `owner.InvalidateEffectiveValue` inside live `ClockBinding.OnInvalidated`. Initial animation application, direct clock evaluation and non-owner clock subscribers remain unwrapped. The canonical `catch (Exception)` has no critical-exception filter. The private legacy serialization constructor and nonserialized context fields follow the official implementation; this does not establish a supported modern formatter workflow.

The diagnostic matches independent official XML fixtures for neutral text and all 13 translations, with en-US fallback and fr-CA parent fallback under both en-US and fr-FR formatting cultures: 32 exact-message cases. Arguments are strings, so the checks do not invent numeric formatting behavior.

Full public/protected metadata is raw-exact against the matching official WPF 10.0.13 NuGet runtime assembly, with 107 rejected leaf mutations. The 10.0.13 reference assembly differs solely in the Serializable type flag. That difference is retained without normalization; reference metadata is not raw-exact. Package SHA512 and exact upstream commit provenance are retained. No genuine Windows WPF execution is claimed.

The final actual .NET 10.0.13 child passed 42 TUnit tests, exit 0 without timeout. Coverage passed at 21/21 executable lines (100%); zero branches means branch coverage is N/A. Scope is the whole exception, whole resource helper and whole changed `Animatable.cs` lines 498–510 try/catch block. The 14 resource declarations are non-executable. The combined V1108 wrapper exited 1 despite this child and final coverage gates passing; no whole-wrapper pass is claimed.

The genuine-reference-compiled caller executed against the product actor, exit 0 without timeout. Strict net8.0, net9.0, net10.0 and net11.0 builds passed with zero warnings/errors. The [evidence dossier](validation/animation-exception-2026-10-17/README.md) retains scoped sources, metadata, official guidance, process and coverage receipts, and full six-module/1,026-document frozen actor identity proof. This establishes the narrow exception contract, not full animation-engine or rendering parity.
