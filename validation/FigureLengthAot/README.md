# FigureLengthAot

Checks `FigureLength` type converter discovery and conversion.
It also checks that a converter added at run time wins, and can be removed.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/FigureLengthAot/FigureLengthAot.csproj -c Release -r linux-x64 -o artifacts/FigureLengthAot
artifacts/FigureLengthAot/FigureLengthAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
