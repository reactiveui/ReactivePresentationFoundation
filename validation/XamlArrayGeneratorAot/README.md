# XamlArrayGeneratorAot

Checks that the source generator registers the array types that XAML code creates directly.
A type passed in indirectly stays unregistered.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XamlArrayGeneratorAot/XamlArrayGeneratorAot.csproj -c Release -r linux-x64 -o artifacts/XamlArrayGeneratorAot
artifacts/XamlArrayGeneratorAot/XamlArrayGeneratorAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
