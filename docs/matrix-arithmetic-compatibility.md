# Matrix arithmetic compatibility

The managed matrix foundation follows `dotnet/wpf` v10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`, WindowsBase `Matrix.cs` and shared
`MatrixUtil.cs`. It retains the distinguished identity, translation, scaling,
scaling-plus-translation and general arithmetic states. Construction and mutation
history determine which multiplication path runs; deriving the state only from
current coefficients loses observable behavior.

Specialized operations avoid arithmetic on absent coefficients. This preserves
finite diagonal coefficients around nonfinite skews and avoids introducing
`0 * NaN` into coefficients that WPF copies directly. Setters, matrix factories,
translation, inversion, and point/vector transforms retain the source states.
Signed zeros survive the same source paths. `SkewTransform.Value` separately
follows WPF's zero-center guard, omitting both center translations when the
center is zero. The explicit formatting-interface parameter is named `provider`,
matching the reference declaration.

A separate same-host oracle extracts the genuine managed numeric source, with a
namespace rename, storage-only Point/Vector carriers and unrelated formatting and
rectangle helpers removed. It uses the source's `DoubleUtil.IsZero` predicate.
The archived C# generator, canonical snapshots, comparison harness and provenance
are in [source oracle](validation/matrix-arithmetic-2026-10-23/source-oracle/Provenance.cs).
The comparison covers constructor/setter/reset history, 3,000 five-step mutation
histories, 40,000 products, post-product mutation, inversion and point/vector
transformation. All 25 multiplication-state pairs must occur for the harness to
succeed. Coefficients compare by bits, including signed zero; any two NaNs are
considered equal regardless of payload. This is managed source-derived evidence
on the Linux host, not execution of Windows WPF binaries or native code.

The work does not establish full WPF geometry parity. Transform bounds,
flattening, native curve processing and the larger markup loader retain their
separate validation and implementation requirements.

The oracle completed 586,146 checks with zero differences and all 25 arithmetic
state pairs represented. It was rerun against the final product DLL after the
formatting parameter correction. Public/protected declarations plus explicit
interfaces have no missing or extra entries in the scoped reference audit.
The method-scoped `SST1318` suppression preserves WPF's formatting parameter name;
it does not suppress numeric validation.

Local Linux validation on 23 October 2026 passed 78 selected unit/rendering cases,
including 15 Skia cases. Strict presentation, WindowsBase test and Skia builds
report zero warnings or errors. See the
[receipts](validation/matrix-arithmetic-2026-10-23/tests.json).
