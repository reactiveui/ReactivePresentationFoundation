# XamlAttributeTypeNameAot

Checks the registry that resolves type names written in attributes.
It covers assembly context, misses, duplicates and conflicts.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XamlAttributeTypeNameAot/XamlAttributeTypeNameAot.csproj -c Release -r linux-x64 -o artifacts/XamlAttributeTypeNameAot
artifacts/XamlAttributeTypeNameAot/XamlAttributeTypeNameAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
