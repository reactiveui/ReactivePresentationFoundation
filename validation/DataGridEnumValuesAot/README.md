# DataGridEnumValuesAot

Checks the typed factory that lists enum values for data grid columns.
Add `-p:RPFGridForceRegistered=true` to turn the dynamic fallback off.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/DataGridEnumValuesAot/DataGridEnumValuesAot.csproj -c Release -r linux-x64 -o artifacts/DataGridEnumValuesAot
artifacts/DataGridEnumValuesAot/DataGridEnumValuesAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
