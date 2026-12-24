# StandardColorProfileAot

Checks the fallback color profile builder and the matrix profile parser.
A **matrix profile** maps device colors with a 3 by 3 matrix and tone curves.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/StandardColorProfileAot/StandardColorProfileAot.csproj -c Release -r linux-x64 -o artifacts/StandardColorProfileAot
artifacts/StandardColorProfileAot/StandardColorProfileAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
