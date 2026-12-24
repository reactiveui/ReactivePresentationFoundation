# XamlValueConverterNarrowAot

Checks a directly named converter that is not for an enum, with registered types only.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XamlValueConverterNarrowAot/XamlValueConverterNarrowAot.csproj -c Release -r linux-x64 -o artifacts/XamlValueConverterNarrowAot
artifacts/XamlValueConverterNarrowAot/XamlValueConverterNarrowAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
