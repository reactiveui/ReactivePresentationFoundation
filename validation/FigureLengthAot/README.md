# FigureLength Native AOT validation

This TUnit fixture links the production `FigureLength` types and runtime registry. It checks the `TypeConverterAttribute` constructor and runtime name, registered converter discovery and conversion, and a dynamically added converter's precedence and removal. The assembly-wide generator is disabled to isolate this converter from the remaining full-framework AOT regression.

```sh
dotnet publish validation/FigureLengthAot/FigureLengthAot.csproj -c Release -r linux-x64 --self-contained true
./validation/FigureLengthAot/bin/Release/net10.0/linux-x64/publish/FigureLengthAot
dotnet run --project validation/FigureLengthAot/FigureLengthAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false
dotnet run --project validation/FigureLengthAot/FigureLengthAot.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
```

The strict `linux-x64` Native AOT fixture ran on Fedora 45 WSL, and both managed modes ran on Windows. The `net10.0-macos` platform target cross-compiled on Windows. Windows Native AOT requires an unavailable C++ platform linker, and native macOS execution was not verified. The fixture does not establish full document or folder-dialog AOT support.
