# BitmapPalettes RPF validation

These TUnit projects compare RPF's 24 predefined palette properties with the
genuine WPF 10.0.13 snapshot in `../BitmapPalettesOracle`. The contract project
checks the full ordered color lists, public properties, caching, aliases, and
read-only collections. The first-access project runs separately so every
independent palette can be initialized on its own dispatcher thread.

From the repository root, run each project in a separate test process:

```powershell
dotnet test --project validation/BitmapPalettesRpf/Contracts/BitmapPalettesContracts.csproj -c Release
dotnet test --project validation/BitmapPalettesRpf/BitmapPalettesRpf.csproj -c Release
```

The snapshot is copied to the output of both the contract project and
`RPF.Presentation.Tests`. Set `RPF_WPF_PALETTE_SNAPSHOT` to override that copy.

Verified on Windows and Fedora Linux: contract tests 3/3 and first-access test
1/1 pass on each platform. The macOS target cross-compiles; its tests have not
been run on a macOS host. Native AOT execution has not been verified.
