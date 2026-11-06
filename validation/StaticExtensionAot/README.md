# Static extension Native AOT validation

This TUnit executable references the real standalone System.Xaml assembly with reflection fallback disabled. It exercises
registered static-member lookup, inherited private getters, write-only hiding, resolver lookup, getter exceptions and
enum parsing under Native AOT. It does not prove complete XAML writer or application Native AOT support.

```sh
dotnet publish validation/StaticExtensionAot/StaticExtensionAot.csproj -c Release -r linux-x64 --self-contained true
./validation/StaticExtensionAot/bin/Release/net10.0/linux-x64/publish/StaticExtensionAot
```
