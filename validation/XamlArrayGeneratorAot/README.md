# Generated XAML array Native AOT fixture

This TUnit source-project fixture verifies generated array registration for direct constructors, an assigned type,
and an element type from a referenced project that does not run the generator. It also checks that an indirectly supplied
type remains unregistered. Publish and run on an AOT-capable host:

```sh
dotnet publish validation/XamlArrayGeneratorAot/XamlArrayGeneratorAot.csproj -c Release -r linux-x64 -o /tmp/rpf-xaml-array-generator-aot
/tmp/rpf-xaml-array-generator-aot/XamlArrayGeneratorAot --progress off --zero-tests-policy strict
```

This does not establish support for arbitrary runtime XAML, a complete application, or the guarded standalone package.
