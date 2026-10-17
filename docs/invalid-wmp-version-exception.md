# InvalidWmpVersionException

`System.Windows.Media.InvalidWmpVersionException` derives from `SystemException`. It exposes default, message, and message/inner-exception constructors plus a protected legacy serialization constructor. Message, inner exception, HResult, and serialization state follow the inherited BCL exception contract. The public parameters retain WPF's oblivious nullability; null messages and inner exceptions are accepted. The class remains derivable and `[Serializable]`.

This is a managed exception surface only. It does not detect installed Windows Media Player versions, provide playback, or establish native media support.

The [focused harness](../validation/InvalidWmpVersionExceptionParityV1041/README.md) and [sealed evidence capsule](validation/invalid-wmp-version-exception-2026-10-17/README.md) retain five passing TUnit tests on .NET 10.0.13 and whole-class coverage of 8/8 executable lines. There are no executable branches, so branch coverage is N/A.

Full public/protected metadata matches the official NuGet WPF 10.0.13 runtime assembly raw-exact, with 75 mutation checks rejected. The matching official reference assembly omits the Serializable type flag: reference/product raw metadata therefore differs solely on that flag. The product preserves runtime serialization compatibility; no normalization of that discrepancy is claimed. Official runtime metadata inspection is not genuine Windows WPF execution. A caller compiled against official references executed against the product actor successfully.
