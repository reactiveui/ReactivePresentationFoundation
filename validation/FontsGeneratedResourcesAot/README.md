# FontsGeneratedResourcesAot

Checks loading fonts from generated application resources and content files.
It covers escaped names, missing resources, precedence and registered packages.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot.csproj -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -o artifacts/FontsGeneratedResourcesAot
artifacts/FontsGeneratedResourcesAot/FontsGeneratedResourcesAot --progress off
```

`Generated.g.resources` is the input that the tests embed.

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
