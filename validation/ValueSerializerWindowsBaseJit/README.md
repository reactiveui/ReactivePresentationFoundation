# Value serializer WindowsBase JIT fixture

This source-project TUnit fixture verifies generated converter registration for external class and enum value types
when WindowsBase and registered-only discovery are enabled. Run it on a dynamic-code runtime:

```sh
dotnet run --project validation/ValueSerializerWindowsBaseJit/ValueSerializerWindowsBaseJit.csproj -- --progress off --zero-tests-policy strict
```

It does not establish full WindowsBase Native AOT support. The standalone strict Native AOT and provider lifecycle
fixtures exercise separately documented paths.
