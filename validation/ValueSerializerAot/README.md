# Value serializer Native AOT fixture

This source-project TUnit fixture opts into registered-only serializer discovery and tests selected type, string,
property and changing-provider attribute cases, including direct type calls and inherited serializers from a referenced
project that does not run the generator. Publish and run it on a Native AOT-capable host, for example:

```sh
dotnet publish validation/ValueSerializerAot/ValueSerializerAot.csproj -c Release -r linux-x64 -o /tmp/rpf-value-serializer-aot
/tmp/rpf-value-serializer-aot/ValueSerializerAot --progress off --zero-tests-policy strict
```

The fixture does not exercise the standalone System.Xaml package, whose existing `RPF0011` guard rejects Native AOT
publishing, or establish full application or arbitrary runtime XAML support.
