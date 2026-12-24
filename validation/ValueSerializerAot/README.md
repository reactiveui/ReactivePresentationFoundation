# ValueSerializerAot

Checks how value serializers are found when only registered types are allowed.
It includes types from a referenced project that does not run the source generator.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/ValueSerializerAot/ValueSerializerAot.csproj -c Release -r linux-x64 -o artifacts/ValueSerializerAot
artifacts/ValueSerializerAot/ValueSerializerAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
