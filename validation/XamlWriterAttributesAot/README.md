# XAML writer type-attribute checks

This source-linked fixture sets `RPF.XamlWriterAttributeReflectionFallbackEnabled` to `false` and checks registered type attributes, direct TypeDescriptor registration, and type-provider addition and removal. Its early-provider case also records a limitation: on the tested runtime, installing a provider before registration can create unregistered reflection metadata that later registration does not upgrade. Ordinary `TypeDescriptor.GetAttributes` still observes that provider, while the registered-only lookup throws.

On Fedora 45, all three cases passed in a strict Linux x64 Native AOT publish with fresh native analysis. The companion managed fixture verifies that the default lookup does not initialize unrelated type registrations, and checks its probe by intentionally initializing the registry afterward. These fixtures isolate the attribute helper; they do not establish full writer or application Native AOT support. Windows and macOS execution remain unverified.

```sh
dotnet publish validation/XamlWriterAttributesAot/XamlWriterAttributesAot.csproj -c Release -r linux-x64 --self-contained true
./validation/XamlWriterAttributesAot/bin/Release/net10.0/linux-x64/publish/XamlWriterAttributesAot
dotnet run --project validation/XamlWriterAttributesAot/Jit/XamlWriterAttributesJit.csproj -c Release
```
