# Validation commands

The commands ran from the repository root with `PATH=/workspace/toolchains/dotnet:$PATH` and `DOTNET_CLI_HOME=/workspace/toolchains/dotnet-home`.

```text
dotnet restore src/RPF.PresentationCore/RPF.PresentationCore.csproj -p:TargetFramework=<TFM>
dotnet restore build/tasks/SystemWindowsExtensionsOwner/SystemWindowsExtensionsOwner.csproj
dotnet build src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release -f <TFM> --no-restore
```

The sequence passed for `<TFM>` values `net8.0`, `net9.0`, `net10.0`, and `net11.0`, each with zero warnings and errors. The corresponding `build-net*.log` files preserve the summaries.

```text
dotnet run --project validation/GestureRecognitionResultParityV3953/FocusedTests/FocusedTests.csproj -c Release -f net10.0 --no-build --no-restore -- --coverage --coverage-output-format cobertura
dotnet validation/GestureRecognitionResultParityV3953/Metadata/bin/Release/net10.0/GestureRecognitionResultParity.Metadata.dll <REF> <runtime> <candidate> <source> <coverage> <receipt>
dotnet validation/GestureRecognitionResultParityV3953/GenuineCaller/Host/bin/Release/net10.0/Host.dll validation/GestureRecognitionResultParityV3953/GenuineCaller/Caller/bin/Release/net10.0/GenuineGestureRecognitionResultCaller.dll
dotnet pack src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release --no-build --no-restore -o validation/GestureRecognitionResultParityV3953/records/package
```

The focused test, metadata/IL/mutation/coverage gate, genuine REF-compiled caller, and package verification all passed. The package-content receipt confirms that every packaged `PresentationCore.dll` byte-matches the corresponding strict-build assembly.
