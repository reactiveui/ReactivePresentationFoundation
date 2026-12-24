# InputSerializerAot

Checks the key, modifier and mouse action value serializers and their enum converters.
It covers custom type providers in both conversion directions.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/InputSerializerAot/InputSerializerAot.csproj -c Release -r linux-x64 -o artifacts/InputSerializerAot
artifacts/InputSerializerAot/InputSerializerAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
