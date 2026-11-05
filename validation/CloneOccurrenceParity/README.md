# Clone occurrence parity

The same TUnit cases run against genuine Windows WPF 10.0.13 and RPF. They check
all four Freezable copy variants: mutable brush and mesh occurrences are copied
independently, including mutable position collections. Frozen brush occurrences
retain identity only with `GetAsFrozen` and `GetCurrentValueAsFrozen`.

The WPF runtime is pinned to 10.0.13 with roll-forward disabled. Run on Windows:

```powershell
dotnet test --project validation/CloneOccurrenceParity/Oracle.csproj -m:1
dotnet test --project validation/CloneOccurrenceParity/Candidate/Candidate.csproj -m:1
```

The candidate project also runs on Linux and macOS. Use separate
`--artifacts-path` directories for concurrent builds.
