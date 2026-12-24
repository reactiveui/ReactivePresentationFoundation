# CommandConverterAot

Checks that `CommandConverter` turns command text into commands with each reflection fallback off.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root. Repeat with `net11.0` in place of `net10.0`.

```sh
dotnet publish validation/CommandConverterAot/CommandConverterAot.csproj -f net10.0 -c Release -r linux-x64 -o artifacts/command-converter-aot-net10.0
artifacts/command-converter-aot-net10.0/CommandConverterAot --progress off
```

The publish treats trim and AOT warnings as errors. A test failure means command text no longer converts.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
