# PropertyPathConversionAot

Checks value conversion inside property paths.
It covers culture, errors, missing registrations and custom type providers.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/PropertyPathConversionAot/PropertyPathConversionAot.csproj -c Release -r linux-x64 -o artifacts/PropertyPathConversionAot
artifacts/PropertyPathConversionAot/PropertyPathConversionAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
For a normal run, use `dotnet run --project` with `-p:PublishAot=false -p:IsAotCompatible=false`.
