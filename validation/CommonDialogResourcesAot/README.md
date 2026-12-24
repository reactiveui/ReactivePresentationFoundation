# CommonDialogResourcesAot

Checks the translated GTK dialog button labels and the invalid folder warning.
It covers each satellite culture, the neutral culture and parent fallback.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/CommonDialogResourcesAot/CommonDialogResourcesAot.csproj -c Release -r linux-x64 -o artifacts/CommonDialogResourcesAot
artifacts/CommonDialogResourcesAot/CommonDialogResourcesAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
