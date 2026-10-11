# Direct-property factory Native AOT fixture

This standalone TUnit project links the production factory registry and tests registration, replacement, exact keys,
failure handling and concurrent reentry. It does not link the dependency-property descriptor or prove that the full
descriptor pipeline works under Native AOT.
The two tests passed on Fedora Linux with .NET 10 Native AOT. Windows managed execution also passed; native macOS
execution has not been verified.

```sh
dotnet publish validation/DirectPropertyFactoryAot/DirectPropertyFactoryAot.csproj -c Release -r linux-x64 --self-contained true
validation/DirectPropertyFactoryAot/bin/Release/net10.0/linux-x64/publish/DirectPropertyFactoryAot --zero-tests-policy strict
```
