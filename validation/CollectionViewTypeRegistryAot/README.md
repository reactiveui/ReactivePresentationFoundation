# CollectionViewTypeRegistryAot

Checks how collection views find item interfaces and constructors without reflection.
It uses the registered-only setting, which turns the reflection fallback off.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/CollectionViewTypeRegistryAot/CollectionViewTypeRegistryAot.csproj -c Release -r linux-x64 -f net10.0 -p:IlcTreatWarningsAsErrors=true -o artifacts/CollectionViewTypeRegistryAot
artifacts/CollectionViewTypeRegistryAot/CollectionViewTypeRegistryAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
