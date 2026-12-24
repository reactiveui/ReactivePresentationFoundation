# CollectionViewLiteralAot

Checks that a directly written boxed integer is registered for a collection view.
It uses a stand-in view, not the whole control.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/CollectionViewLiteralAot/CollectionViewLiteralAot.csproj -c Release -r linux-x64 -o artifacts/CollectionViewLiteralAot
artifacts/CollectionViewLiteralAot/CollectionViewLiteralAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
