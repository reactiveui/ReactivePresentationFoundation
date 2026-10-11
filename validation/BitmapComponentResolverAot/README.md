# Component assembly resolver Native AOT fixture

This focused TUnit fixture links the production component assembly resolver,
statically roots a component assembly through its marker type, and opens a
generated resource after resolving its version-qualified identity. It does not
establish Native AOT support for unrooted assemblies or the full bitmap pipeline.

For example, on Linux x64:

```sh
dotnet publish validation/BitmapComponentResolverAot -c Release -r linux-x64
validation/BitmapComponentResolverAot/bin/Release/net10.0/linux-x64/publish/BitmapComponentResolverAot
```
