# Pinned-source numeric oracle

The independent C# Program.cs extracts conversion bodies and alpha/Clamp expressions from pinned dotnet/wpf v10.0.13 sources. It compiles no candidate source and references no candidate DLL. The evidence archive retains bounded upstream excerpts, original whole-file hashes and MIT licence. This runs extracted source on Linux x64 .NET 10.0.13, not Windows WPF.

Build Oracle.csproj in Release with the retained SDK configuration and require zero warnings/errors. Execute its Oracle.dll through the bounded launcher with the exact runtime13 host; freeze stdout CSV and stderr runtime/OS/architecture before product testing. The fresh bounded rerun matches the frozen CSV byte-for-byte. Expected data is one header, 256 D rows and 800 F rows, SHA-256 `89fda10d089205eba640a284c2b50521ddbcafe9e756b3a658b263e42b3bc8a8`.

Set COLOR_VALUE_ORACLE_CSV to the frozen absolute CSV path and COLOR_VALUE_ORACLE_SHA256 to that hash. Product tests verify exact input membership and numeric fields. Nonfinite alpha-byte observations remain scoped to the recorded runtime. The actual current run and full receipt are retained in the dated dossier; no lost historical run is credited.
