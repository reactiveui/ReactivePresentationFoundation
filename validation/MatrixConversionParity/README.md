# Matrix conversion parity evidence

The independent root review on 2026-10-16 passed for the frozen `matrix-converters-composed-v18` actor. This evidence covers `Matrix.Parse`/formatting, `MatrixConverter`, and `MatrixValueSerializer`; it does not establish Matrix algebra or native rendering parity. The behavior is described in [Matrix text conversion](../../docs/matrix-conversion.md).

| Check | Root v18 result |
| --- | --- |
| Focused test runs | 2 passed, 0 failed, 0 skipped in each run |
| Genuine public managed observations | 1,149/1,149 exact matches |
| Canonical declaration comparison | Exact for all three types |
| Changed-scope executable lines | 28/28 (100%) |
| Changed-scope branches | 18/18 (100%) |
| Post-collection restoration | Original actor and caller copies restored to their pinned hashes |

The root's plain-run log is [root-v18-plain.txt](records/root-v18-plain.txt.gz); the coverage run log is [root-v18-coverage.txt](records/root-v18-coverage.txt.gz). The durable evidence packet is retained under [records](records/), including [runtime observations](records/root-v18-plain-runtime.json.gz), [normalized public metadata](records/root-v18-normalized-metadata.json), the [coverage report](records/root-v18-coverage.cobertura.xml.gz), and its [coverage receipt](records/root-v18-coverage-receipt.json). Worker evidence is retained separately and is supplementary; acceptance is based on the root rerun.

The unchanged typed caller in `Genuine/Calls.cs` was compiled against the official WindowsDesktop 10.0.13 `WindowsBase` and `System.Xaml` references. The public managed oracle ran that caller against the genuine managed runtime; the focused run used the same caller with the root-built product actor. Observations include converter and serializer capability/conversion paths, identity and six-coefficient inputs, provider/culture formatting, and malformed values, with duplicate generated rows retained. The acceptance comparison includes results and exception type, message, and parameter name. Metadata comparison spans the full public/protected declarations, attribute constructor signatures and payloads, nullable metadata, interfaces, method and parameter flags, and names for all three types.

Coverage is from one unfiltered actual-DLL report, without report merging or source/member filters. The [coverage receipt](records/root-v18-coverage-receipt.json) records 28/28 lines and 18/18 branches over all executable lines in `MatrixConverter.cs` and `MatrixValueSerializer.cs`, plus the complete changed parser/formatter spans in `Matrix.cs`. Whole-assembly coverage percentages are not the changed-scope denominators.

The accepted actor is `artifacts/matrix-converters-composed-v18/actor/RPF.WindowsBase.dll`, SHA-256 `643fc327b42413717fc2298f8b8bf5ac42ea729d3ed05589889c3757ea7cbf05`. The genuine caller DLL SHA-256 is `a6a206b62c04faf4b50f08eff67a1a4fc407a9012640c5e0dda8d232b8a5257b`; its PDB SHA-256 is `6533e21df6f625c59eb3eb02a9ed1e20e36544fe3491c1a5cf572295eca6181d`. Frozen source hashes are recorded in [frozen-source.sha256](records/frozen-source.sha256), and caller identities in [frozen-caller.sha256](records/frozen-caller.sha256). The root before/after receipts bind the actor and caller copies used for plain and coverage execution.

The actual managed `Matrix` occupies 56 bytes. The canonical reference stub reports `ClassLayout.Size=1`; that stripped stub value is not the runtime value and is not compared as a storage-size parity requirement.

Root rerun command, from the repository root with the accepted actor and validation prerequisites available:

```sh
bash validation/MatrixConversionParity/rerun.sh \
  artifacts/matrix-converters-composed-v18/actor \
  validation/MatrixConversionParity/records/root-v18 \
  validation/MatrixConversionParity/bin/root-v18
```

The launcher verifies frozen source and caller hashes, builds validation projects, runs isolated plain and coverage modes, compares normalized metadata and observations against retained public reference evidence, and writes receipts under the selected prefix. It does not rebuild the producer actor. Preserve the frozen packet when rerunning; use a fresh record prefix and runner directory for new output.
