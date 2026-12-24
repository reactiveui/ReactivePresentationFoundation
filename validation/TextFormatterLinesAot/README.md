# TextFormatterLinesAot

Runs the portable text formatter line tests through the public `TextFormatter` API.
They cover wrapping, tabs, bidirectional text, hit testing, caret movement and drawing.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/TextFormatterLinesAot/TextFormatterLinesAot.csproj -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -o artifacts/TextFormatterLinesAot
artifacts/TextFormatterLinesAot/TextFormatterLinesAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
