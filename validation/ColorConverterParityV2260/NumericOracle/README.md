# Independent numeric source oracle

This directory preserves the actual compile inputs from `/tmp/color-numeric-oracle-v2218/source`: Program.cs, Vectors.cs, CanonicalColor.cs and unchanged pinned/FloatUtil.v10.0.13.cs, plus the project, license, provenance and schema. Oracle.csproj explicitly lists those four C# files and references no RPF code. The full pinned Color.v10.0.13.cs is deliberately excluded: it was a provenance reference, never a compile input. Retrieve it from the upstream URL and verify its hash recorded in PROVENANCE.txt when auditing the extraction map.

ORIGINAL-PRIVATE-SOURCE-SHA256.txt is an unchanged historical manifest for the original private tree, including the omitted full Color reference. It is not a verification manifest for this public directory. The parent SOURCE-SHA256SUMS is the fresh public inventory. PROVENANCE.txt and SCHEMA-AND-FREEZE.txt preserve preparation-time statements; they describe that stage, not the later recorded execution. The original full source remains privately at `/tmp/color-numeric-oracle-v2218/source/pinned/Color.v10.0.13.cs`.

The executed strict build was `/tmp/color-numeric-v2218-oracle-build.log`; run evidence was `/tmp/color-numeric-v2218-oracle-run`. Root froze the 1,760-row, 33-field numeric CSV before candidate execution, SHA-256 `d0dc5fa4720c4c5954d24642f06f4f05ef32b77cd55cd69a8bb2440b181d4e84`. Use the parent-pinned SDK and Linux x64 runtime 10.0.13; from the parent fixture directory:

```bash
"$DOTNET" build NumericOracle/Oracle.csproj -c Release -r linux-x64 -warnaserror
"$DOTNET" NumericOracle/bin/Release/net10.0/linux-x64/Oracle.dll > "$NEW_NUMERIC_CSV" 2> "$NEW_NUMERIC_LOG"
"$DOTNET" NumericOracle/bin/Release/net10.0/linux-x64/Oracle.dll --keys > "$NEW_NUMERIC_KEYS"
"$DOTNET" build CoreOracle/Oracle.csproj -c Release -r linux-x64 -warnaserror
"$DOTNET" CoreOracle/bin/Release/net10.0/linux-x64/Oracle.dll > "$NEW_CORE_CSV" 2> "$NEW_CORE_LOG"
```

Use new absolute output paths, require successful exit and runtime/architecture evidence, validate complete schema and matrices, then freeze SHA-256 and lengths before any candidate run. Supply both CSV paths and hashes to the focused fixture. CoreOracle retains only its actual project and Program.cs compile inputs from `/tmp/color-v2167-oracle/source`; its frozen core CSV contains 1,056 vectors and is independently required.

This bounded oracle runs extracted context-null upstream source on Linux, including genuine FloatUtil. It is source-derived evidence and does not execute Windows WPF. Numeric expression order is retained; structural extraction adaptations and upstream/license provenance are documented in PROVENANCE.txt. Unchecked nonfinite alpha casts are specific to the recorded runtime/architecture. ICC/native profile states and complete runtime parity are outside scope.
