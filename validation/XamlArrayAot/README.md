# XAML array Native AOT fixture

This source-project TUnit fixture disables the dynamic array creation fallback and exercises explicitly registered
element types, including a custom type wrapper that must not match a registered runtime type. Publish and run it on a
Native AOT-capable host, for example:

```sh
dotnet publish validation/XamlArrayAot/XamlArrayAot.csproj -c Release -r linux-x64 -o /tmp/rpf-xaml-array-aot
/tmp/rpf-xaml-array-aot/XamlArrayAot --progress off --zero-tests-policy strict
```

The fixture does not exercise the standalone System.Xaml package, whose existing `RPF0011` guard rejects Native AOT
publishing, or establish full application or arbitrary runtime XAML support.
