# XamlWriterAttributesAot

Checks how the XAML writer reads type attributes with the reflection fallback off.
A type provider added before registration can hide later metadata. One test covers this limit.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

```sh
dotnet publish validation/XamlWriterAttributesAot/XamlWriterAttributesAot.csproj -c Release -r linux-x64 -o artifacts/XamlWriterAttributesAot
artifacts/XamlWriterAttributesAot/XamlWriterAttributesAot --progress off
dotnet run --project validation/XamlWriterAttributesAot/Jit/XamlWriterAttributesJit.csproj -c Release
```

The last command checks the default path on the normal runtime.

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
