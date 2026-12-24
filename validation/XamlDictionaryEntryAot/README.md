# XamlDictionaryEntryAot

Checks how the XAML object reader reads dictionary entry keys and values without reflection.
It uses `RPF.XamlDictionaryEntryRegistry`.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/XamlDictionaryEntryAot/XamlDictionaryEntryAot.csproj -c Release -r linux-x64 -o artifacts/XamlDictionaryEntryAot
artifacts/XamlDictionaryEntryAot/XamlDictionaryEntryAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
