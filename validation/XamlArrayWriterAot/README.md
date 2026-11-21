# Registered XAML array type checks

This focused fixture links the production array registry into a small test assembly and disables `RPF.XamlArrayDynamicCodeFallbackEnabled`. It checks that registered vector types preserve CLR array assignability for reference, value and nested arrays, and that unregistered and projected types are rejected while a null element type keeps the writer's original failure. Applications opting into registered-only array operations must register each exact element type with `RPF.XamlArrayRegistration<T>.Register()` before the writer checks an array extension.

Both cases passed on Fedora 45 in a strict Linux x64 Native AOT publish with fresh native analysis. This fixture checks the registry and type comparisons; it does not exercise the complete XAML writer or establish full application Native AOT support. Windows and macOS execution remain unverified.

```sh
dotnet publish validation/XamlArrayWriterAot/XamlArrayWriterAot.csproj -c Release -r linux-x64 --self-contained true
./validation/XamlArrayWriterAot/bin/Release/net10.0/linux-x64/publish/XamlArrayWriterAot
```
