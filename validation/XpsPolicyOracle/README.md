# XPS part policy oracle

This project runs the shared `XpsPartPolicyTests` against the private WPF XPS policy implementation. It checks selected content-type metadata, root namespaces, URI extraction, and the dictionary `Source` exception. The same test file exercises RPF when compiled in its normal test project.

The oracle requires Windows with the .NET 10.0.13 Windows Desktop runtime installed. The project pins that runtime and disables roll-forward. From the repository root, the following command passed all 20 cases on Windows:

```powershell
dotnet run --project validation/XpsPolicyOracle/Genuine/Genuine.csproj --configuration Release --artifacts-path validation/local-results/xps-review-new/artifacts -- --results-directory validation/local-results/xps-review-new/results --report-trx
```

The oracle relies on private WPF types and members through reflection, so it is specific to the pinned runtime. It checks only the listed policy cases; it does not verify full XPS document loading or establish XPS parity. Running it alone does not run the RPF implementation or verify Linux or macOS.
