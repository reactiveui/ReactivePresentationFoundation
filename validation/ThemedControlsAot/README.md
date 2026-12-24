# ThemedControlsAot

Checks that built-in controls get their theme template, measure and arrange under Native AOT.
It registers the Aero2 theme the way an application does, and also covers Fluent.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/ThemedControlsAot/ThemedControlsAot.csproj -c Release -r linux-x64 -o artifacts/ThemedControlsAot
artifacts/ThemedControlsAot/ThemedControlsAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
