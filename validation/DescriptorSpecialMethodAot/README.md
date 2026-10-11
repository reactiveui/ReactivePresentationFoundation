# Special-method registration Native AOT fixture

This source-linked TUnit fixture checks registration and current `TypeDescriptionProvider` projection with public and nonpublic method lookup. It uses the actual WindowsBase registry implementation and exception; it does not exercise the complete descriptor implementation or establish its Native AOT support.

The strict Native AOT fixture passed on Fedora Linux WSL; its managed test run also passed on Windows. Native macOS has not been tested.

On Linux with the Native AOT toolchain installed:

```sh
dotnet publish validation/DescriptorSpecialMethodAot/DescriptorSpecialMethodAot.csproj -c Release -r linux-x64 --self-contained true
validation/DescriptorSpecialMethodAot/bin/Release/net10.0/linux-x64/publish/DescriptorSpecialMethodAot
```
