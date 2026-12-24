# NavigationAot

Checks that a `Frame` navigates to compiled pages by relative and `pack://` URIs.
It also checks the order of the navigation events.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/NavigationAot/NavigationAot.csproj -c Release -r linux-x64 -o artifacts/NavigationAot
artifacts/NavigationAot/NavigationAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
