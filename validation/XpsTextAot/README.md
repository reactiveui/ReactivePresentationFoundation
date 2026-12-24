# XpsTextAot

Runs XPS document and text tests, shared with the regular test projects, under Native AOT.
**XPS** is a fixed page document format.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XpsTextAot/XpsTextAot.csproj -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -o artifacts/XpsTextAot
artifacts/XpsTextAot/XpsTextAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
