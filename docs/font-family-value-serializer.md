# Font family value serializer

`System.Windows.Media.FontFamilyValueSerializer` is a public, non-sealed `ValueSerializer`. `FontFamily` carries its discovery attribute. `CanConvertFromString` always returns true, but `ConvertFromString` rejects null and empty text with `NotSupportedException`. Nonempty text, including whitespace, is preserved as `FontFamily.Source` without culture-dependent conversion.

`CanConvertToString` accepts a `FontFamily`, including derived instances, only when its source is nonempty. `ConvertToString` returns the source, including an empty source; null, unsupported objects and a null source throw `NotSupportedException`. The public `FontFamily(string)` constructor rejects null with `ArgumentNullException` for `familyName` and accepts empty or whitespace text. Context objects are not consulted.

This is the foundation string contract, not complete `FontFamily` API or font-resolution parity. There is no public anonymous-family constructor. The focused harness uses `RuntimeHelpers.GetUninitializedObject` solely to cover defensive null-source handling; that does not establish anonymous-font support.

The complete serializer metadata compares raw-exact against Microsoft.WindowsDesktop.App.Ref 10.0.13. Discovery is checked separately through source and focused runtime checks. Pinned dotnet/wpf v10.0.0 source supplies implementation guidance. Official references are declaration authorities, not runtime oracles; the genuine Windows oracle project remains unbuilt and unrun.

Two TUnit tests passed in an actual .NET 10.0.13 child with exit code 0. Coverage reached 14/14 executable lines and 8/8 branches (100% each), covering the entire serializer and whole changed constructor (lines 12–16). Both 98% gates passed. The discovery attribute is non-executable. The four-cohort wrapper exited 1 because of unrelated exception tests; this serializer's child and frozen runner checks passed.

The [evidence dossier](validation/font-family-value-serializer-2026-10-17/README.md) retains scoped sources, raw metadata, coverage and process receipts, and the six-module/1,026-document identity proof for the frozen actor. That proof does not describe subsequent repository changes.

The genuine-reference-compiled caller ran against the verified product actor with exit 0 and no timeout. Strict product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings/errors. PresentationFramework logs cover the PresentationCore dependency closure for net8.0, net9.0 and net11.0; separate strict PresentationCore and PresentationFramework net10.0 logs are retained.
