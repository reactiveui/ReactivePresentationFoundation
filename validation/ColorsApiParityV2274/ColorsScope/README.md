# Colors PE/PDB scope resolver

Program.cs, ColorsScope.csproj and CoverageScope.json are byte-identical to the actual updated private helper. The local empty Directory.Build.props prevents inheritance of the parent fixture's net10.0/runtime-10.0.13 policy. This framework-only net8.0 tool reads metadata without executing product code.

Build this project with the reviewed SDK. Execute its built DLL with a pinned installed .NET 8 runtime, or explicitly opt into major roll-forward (`dotnet --roll-forward Major ColorsScope.dll NEWOUT PresentationCore.dll matching.pdb ORIGINALPRODUCERROOT CoverageScope.json`) when the reviewed host provides a newer runtime. Do not assume net8.0 executes on the parent's pinned runtime without this choice. This public layout was not built or executed during publication.

Pass original absolute producer root and exact physical PE/PDB pair; NEWOUT must not exist. The helper verifies identity/checksum, exact semantic inventory, IL and all sequence points, then emits changed-methods.json using `{files:[{path,ranges:[{start,end}]}]}` and a receipt. It does not establish execution coverage, independently audit every product source, or replace postcoverage byte restoration. Historical pre-formatter source is intentionally excluded.
