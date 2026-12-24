# XamlValueConverterFactoryAot

Checks generated converter registration and construction.
It uses stand-ins for the descriptor types, so it does not test System.Xaml itself.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XamlValueConverterFactoryAot/XamlValueConverterFactoryAot.csproj -c Release -r linux-x64 -o artifacts/XamlValueConverterFactoryAot
artifacts/XamlValueConverterFactoryAot/XamlValueConverterFactoryAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
