# Attribute-provider registry Native AOT fixture

This source-linked TUnit fixture exercises registered attribute provider types and public member metadata using the WindowsBase registry implementation. It does not exercise the complete dependency-property descriptor.

The strict Native AOT fixture passed on Fedora Linux WSL, and its managed tests passed on Windows. Native macOS has not been verified.

On Linux with the Native AOT toolchain installed:

```sh
dotnet publish validation/AttributeProviderRegistryAot/AttributeProviderRegistryAot.csproj -c Release -r linux-x64 --self-contained true
validation/AttributeProviderRegistryAot/bin/Release/net10.0/linux-x64/publish/AttributeProviderRegistryAot
```
