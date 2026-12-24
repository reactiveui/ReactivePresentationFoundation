# ShaderEffectAot

Checks cloning of custom shader effects through `RPF.ShaderEffectTypeRegistry`.
`RegistryNative` tests the registry alone in a small native program.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

```sh
dotnet publish validation/ShaderEffectAot/RegistryNative/RegistryNative.csproj -c Release -r linux-x64 -o artifacts/shader-registry
artifacts/shader-registry/RegistryNative --progress off
```

For the framework clone tests, use a normal run:

```sh
dotnet test --project validation/ShaderEffectAot/ShaderEffectAot.csproj -c Release -p:PublishAot=false
```

A failure means a registered effect cannot be cloned, or an unregistered one is accepted.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
