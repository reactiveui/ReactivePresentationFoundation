# Point3DConverter validation harness

The Metadata project compares the complete declared public contract and effective nullability against Microsoft.WindowsDesktop.App.Ref 10.0.13. GenuineCaller compiles against the genuine reference; CallerHost replays that unchanged caller in an isolated actor context. FocusedTests contains three TUnit tests for product behavior and metadata. Product execution is not evidence of genuine native parity.

The retained run used `/workspace/toolchains/dotnet/dotnet`, private actor `/tmp/value-converters-v811-actor`, output `/tmp/value-converters-v812`, and metadata controls `/tmp/value-converters-v814`. Run from the repository root with the installed SDK and NuGet cache configured. Representative reproduction commands (these document invocation shapes; do not overwrite the retained receipts):

```sh
harness=validation/Point3DConverterParityV803
actor=/tmp/value-converters-v811-actor
out=/tmp/point3d-reproduction
mkdir -p "$out"
for project in Metadata GenuineCaller CallerHost FocusedTests; do
  dotnet build "$harness/$project/$project.csproj" -c Release -p:CandidateDir="$actor"
done
metadata="$harness/Metadata/bin/Release/net10.0/Metadata.dll"
reference=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll
dotnet "$metadata" "$reference" "$out/reference.xml" > "$out/reference.json"
dotnet "$metadata" "$actor/PresentationCore.dll" "$out/product.xml" > "$out/product.json"
dotnet "$metadata" compare "$out/reference.json" "$out/product.json"
dotnet "$harness/FocusedTests/bin/Release/net10.0/FocusedTests.dll" --coverage --coverage-output-format cobertura --results-directory "$out/results"
caller="$harness/GenuineCaller/bin/Release/net10.0/Point3DConverterReferenceCaller.dll"
host="$harness/CallerHost/bin/Release/net10.0/CallerHost.dll"
for method in Availability Run; do
  dotnet "$host" "$actor/PresentationCore.dll" "$caller" "$method" product > "$out/product-$method.json" 2> "$out/product-$method.stderr"
done
```

For genuine replay, supply the installed genuine runtime PresentationCore.dll and the `genuine` origin instead. Retained genuine Availability and Run failed during DirectWriteForwarder initialization because `api-ms-win-crt-heap-l1-1-0.dll` was unavailable. Preserve such envelopes as failures, never goldens. Metadata XML output is selected canonical reference documentation, not independently generated product documentation. The metadata control receipts include whitespace acceptance and type-name, type-flags and parameter-name rejection. Complete underlying Point3D parsing grammar is outside this validation scope.

See [the dated dossier](../../docs/validation/point3d-conversion-2026-10-17/README.md) for exact retained results and source hashes. Reproduction also requires product dependencies, reference/runtime packs and packages omitted from the archive.
