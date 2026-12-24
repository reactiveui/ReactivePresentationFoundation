# BitmapComponentResolverAot

Checks that a component assembly resolves by its versioned name under Native AOT.
The test then opens a generated resource from that assembly.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/BitmapComponentResolverAot/BitmapComponentResolverAot.csproj -c Release -r linux-x64 -o artifacts/BitmapComponentResolverAot
artifacts/BitmapComponentResolverAot/BitmapComponentResolverAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
