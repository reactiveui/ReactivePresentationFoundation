# XamlCollectionMethodAot

Checks how the XAML object reader finds `Add` methods on read-only collections.
It uses `RPF.XamlCollectionMethodRegistry` with the reflection fallback off.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XamlCollectionMethodAot/XamlCollectionMethodAot.csproj -c Release -r linux-x64 -o artifacts/XamlCollectionMethodAot
artifacts/XamlCollectionMethodAot/XamlCollectionMethodAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
