# IccColorAot

Runs the ICC color profile tests from `tests/RPF.Media.Tests` under Native AOT.
**ICC** is a standard file format that describes how a device shows color.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/IccColorAot/IccColorAot.csproj -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -o artifacts/IccColorAot
artifacts/IccColorAot/RPF.Media.Tests --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
Run the program from its output folder, because it reads profile files from there.
