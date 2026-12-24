# XamlShouldSerializeAot

Checks how XAML serialization finds `ShouldSerialize` methods without reflection.
It uses `RPF.XamlShouldSerializeRegistry`.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XamlShouldSerializeAot/XamlShouldSerializeAot.csproj -c Release -r linux-x64 -o artifacts/XamlShouldSerializeAot
artifacts/XamlShouldSerializeAot/XamlShouldSerializeAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
