# Value serializer Native AOT fixture

This source-project TUnit fixture opts into registered-only serializer discovery and tests selected type, string,
property and changing-provider attribute cases, including direct type calls and inherited serializers from a referenced
project that does not run the generator, and converter provider changes. It also checks the dynamic-code-only enum path.
String-valued source and external inherited attributes use generated serializer registration, including nested types;
the fixture checks full assembly identities, property metadata, live provider replacement, and unresolved-name failure.
Publish and run it on a Native AOT-capable host, for example:

```sh
dotnet publish validation/ValueSerializerAot/ValueSerializerAot.csproj -c Release -r linux-x64 -o /tmp/rpf-value-serializer-aot
/tmp/rpf-value-serializer-aot/ValueSerializerAot --progress off --zero-tests-policy strict
```

The fixture does not exercise the standalone System.Xaml package, whose existing `RPF0011` guard rejects Native AOT
publishing, or establish full application or arbitrary runtime XAML support.

For the dynamic-code enum path, build with `-p:PublishAot=false` and run the managed test executable. A normal build of
this project retains its Native AOT runtime feature settings even when the resulting test executable is run as managed code.
