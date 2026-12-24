# RPF.MigrationSample

Checks migration of a WPF window that merges an application resource dictionary.
It links the [migration sample](../../samples/OperationsDashboard/Migration/). Only the SDK line differs from `.csproj.before`.

## Run it

```sh
dotnet run tools/Build.cs -- pack
dotnet build validation/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release -p:RPFBackend=Portable
```

The SDK migration tests check the two project files. `Build.cs` also builds this project during verification.

A failure means the SDK switch needs source changes, or the merged resources do not resolve.
