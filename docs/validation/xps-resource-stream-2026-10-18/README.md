# XpsResourceStream validation — 18 October 2026

This record admits `System.Windows.Xps.Serialization.XpsResourceStream` in physical assembly `ReachFramework`. The [consumer guide](../../xps-resource-stream.md) describes the portable carrier. No `System.Windows.Xps.Packaging.XpsResourceStream` type is part of this work.

## Accepted contract

`XpsResourceStream` is a public, concrete, unsealed, nongeneric direct `System.Object` class. Its public surface is one `XpsResourceStream(Stream stream, Uri uri)` constructor, getter-only `Stream` and `Uri` properties, and parameterless `void Initialize()`.

Construction retains both references unchanged, including null. `Initialize()` clears `_uri` and then `_stream`; repeated calls are harmless. It does not dispose, close, flush, seek, truncate, or otherwise mutate the supplied stream. The class does not implement `IDisposable` or transfer stream ownership.

## Root verification

| Gate | Result |
| --- | --- |
| Strict owner build, `net8.0` | Passed; 0 warnings, 0 errors |
| Strict owner build, `net9.0` | Passed; 0 warnings, 0 errors |
| Strict owner/fixture build, `net10.0` | Passed; 0 warnings, 0 errors |
| Strict owner build, `net11.0` | Passed; 0 warnings, 0 errors |
| Focused tests | 3 discovered, 3 passed, 0 failed, 0 skipped |
| Whole-file coverage | 9/9 executable lines; 0/0 branches (N/A); passed the 98% gate |
| Reference metadata | Raw exact across all declared public/protected metadata |
| Runtime metadata | Raw exact across all declared public/protected metadata |
| Private storage | Focused reflection verifies only mutable private `_stream : Stream` and `_uri : Uri` fields |

The final product source is SHA-256 `416a5b40…`; the final test source is `ce42259b…`; the focused project is `3567963d…`. The coverage collector left the `ReachFramework` DLL/PDB pair byte-identical. Full identities and receipts are in [`ROOT-RESULTS.md`](ROOT-RESULTS.md).

## Root corrections

The accepted static proposal needed three integration-only corrections discovered by strict execution:

1. The first build exposed CA1711 for the canonical WPF type name. A conditional source-level `SuppressMessage` was added. It is absent from emitted metadata because `CODE_ANALYSIS` is not defined.
2. The retained upstream `.cs` excerpt was initially included by the SDK's default compile glob. The fixture now excludes only `Guidance/**/*.cs`; the byte-exact excerpt remains source authority.
3. Strict test analysis required named payload constants, documentation comments, and an equivalent guard-clause form in the assertion helper.

The first four failed build receipts are retained beside the successful fifth build. Independent follow-up review accepted the final corrections without another overlay. The failures are setup/analyzer evidence and do not count as passing gates.

## WPF 10.0.13 authority

The source authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The complete upstream `XpsPackagingPolicy.cs` hashes to `2babd8ec…`; the retained class excerpt hashes to `2aeb718d…`; the complete MIT license hashes to `ae48df11…`.

The genuine 10.0.13 reference `ReachFramework.dll` is `e0778034…`, and the genuine runtime owner is `cf1d5720…`. The final candidate was freshly extracted with those SHA-pinned owner closures. Both raw comparisons passed with 135 rejected leaf mutations and 73 rejected cardinality mutations, showing that the comparator controls were active.

Source and reference evidence is retained under [`validation/ReachXpsResourceStreamParityV3757/Guidance`](../../../validation/ReachXpsResourceStreamParityV3757/Guidance/README.md). The original v3763 source review, v3776 final static admission, and v3782 correction review are retained under [`Evidence/reviews`](Evidence/reviews/). Root build, test, coverage, metadata, actor, and guard evidence is under [`Evidence/root-v3781`](Evidence/root-v3781/).

## Scope limits

This admission covers managed reference storage, getter behavior, null acceptance, reset order, repeated reset, and non-ownership of the stream. It does not create, locate, package, serialize, sign, print, acquire, or release an XPS resource; interpret a URI; perform stream I/O; provide synchronization; call a native API; or establish Windows XPS behavior.
