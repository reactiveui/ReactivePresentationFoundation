# Figure assembly validation

Validated locally on Linux, net10.0, using SDK 11.0.100-rc.2.26504.105.
`tests.json` records 107 passed cases, zero failures and zero skips: 101 managed
geometry cases and six portable Skia cases. The rendering cohort includes two
new checks that convert an ellipse group and a transformed two-arc circle before
drawing their retained cubics to an opaque white Skia surface.

The build receipts include the strict presentation test-only build, full portable
Skia test build (including the current presentation projects), and the subsequent
Skia test-only build for the new pixel cases. All finished with zero warnings and
errors. Tests use the compiled executable's `--treenode-filter '/*/*/CLASS/*'`
selection, `--progress off --no-ansi`, and separate results directories. The JSON
lists each selected class and count; these are focused regressions, not a full
solution test run.

`api.json` reuses the C# audit in
`../brush-nullability-2026-10-23/SourceAudit.cs`, with the types and nullable caller
in `../path-declared-nullability-2026-10-23`. It compares the current assemblies
against Windows Desktop 10.0.13 reference declarations and reports no missing or
extra declared accessible symbols for PathFigure/PathGeometry. Its header records
the excluded custom attributes, recursive annotations, assembly identity and
runtime behavior. Neither successful compilation nor this audit proves arbitrary
prebuilt WPF library compatibility.

The algorithm authority is WPF commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d` (v10.0.13). Managed collectors establish
identity sharing, transform order, figure/segment flags and polysegment minimum
counts. `WpfGfx/core/geometry/utils.cpp` supplies the arc algorithm;
`core/uce/geometry_api.cpp` supplies float narrowing and the output transform.
`include/Generated/wgx_misc.h` declares MilPoint2F as a plain two-float struct;
the native wrapper's uninitialized array therefore does not gain a managed
zero-initialization guarantee. `core/resources/PathGeometryWrapper.cpp` explicitly
assigns the endpoint for its separate nonpositive-piece serialized-path branch.

The tests establish source-derived contracts and operation on this Linux machine.
No Windows or macOS execution oracle was run. The zero-radius fallback and
platform trigonometric limitations are documented in
`../../geometry-figure-assembly.md`. Boolean/custom geometry fallback, approximate
bounds/length routines and whole-product parity remain outstanding.

The final state preserves upstream AT-SPI optimization/SDK commit
`f76eda1aa6b28248f68d8c89e300c490843f2866`, which arrived during validation.
The integrated build and geometry receipts were refreshed after importing it.
The source audit also distinguishes identity stream conversion from path
sharing: WPF `StreamGeometry.GetAsPathGeometry` creates a new parsing context on
each call. Mutable and frozen stream isolation cases cover that distinction.
