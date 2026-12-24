# AttributeProviderRegistryAot

Checks registered attribute provider types and their public member metadata.
It does not test the whole dependency property descriptor.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/AttributeProviderRegistryAot/AttributeProviderRegistryAot.csproj -c Release -r linux-x64 -o artifacts/AttributeProviderRegistryAot
artifacts/AttributeProviderRegistryAot/AttributeProviderRegistryAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
