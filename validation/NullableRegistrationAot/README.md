# NullableRegistrationAot

Checks that types used only as nullable properties are registered for conversion.
`ExternalTypes` turns the source generator off, so `Consumer` must register them.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

```sh
dotnet publish validation/NullableRegistrationAot/Consumer/Consumer.csproj -c Release -r linux-x64 -o artifacts/NullableRegistrationAot
artifacts/NullableRegistrationAot/Consumer --progress off
```

For a normal run with registered types only:

```sh
dotnet run --project validation/NullableRegistrationAot/Consumer/Consumer.csproj -c Release -p:PublishAot=false -p:IsAotCompatible=false -p:DefineConstants=RPF_REGISTERED_TYPES_ONLY
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
