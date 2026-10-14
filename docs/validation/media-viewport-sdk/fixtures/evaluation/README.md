# SDK evaluation and native-input checks

Source-only standalone C# runner. No build, evaluation or native execution has been performed for this definition. Root owns admission and execution. The runner has no external NuGet package references and isolates its tool project from repository package/analyzer imports; production code and tests keep their normal strict configuration.

Supply the actual composed source tree, a fresh absent output directory and this stage's `source-guards.json`. Guards require the final SDK sources, atomic bootstrap/registries, media retirement proposal and published final Application construction sources. A later source repair must receive a separately reviewed guard update; do not silently relax a mismatch.

Build and execute the tool, after activating the installed SDK:

```sh
dotnet build artifacts/sdk-evaluation-native-input-runner-stage/SDKVerificationRunner.csproj -c Release -maxcpucount:1 -p:UseSharedCompilation=false -nr:false
dotnet artifacts/sdk-evaluation-native-input-runner-stage/bin/Release/net10.0/SDKVerificationRunner.dll /absolute/composed/source /absolute/fresh/evaluation-run /absolute/sdk-evaluation-native-input-runner-stage/source-guards.json
```

The tool's BCL project may need ordinary local framework asset initialization for its own compilation. Its evaluation/validation child commands never restore packages, compile the consumer, load a native library or build/pack/publish a project. All arguments are supplied through `ProcessStartInfo.ArgumentList`, not a shell.

Eight external consumer evaluations import the actual `src/RPF.Sdk/Sdk/Sdk.props` and `Sdk.targets`: portable Exe/WinExe defaults, each feature off, both off, portable library, WindowsWpf Exe and central package versions. Each query asserts the complete expected SDK package-reference set, exact `RPF_RUST_*` defines, feature properties, final bootstrap compile inclusion and `Version` versus `VersionOverride`. The version `99.0.0-sdk-evaluation` is an evaluation-only input; no package of that name/version is restored or produced. Native geometry inclusion is explicitly disabled so its optional reference does not obscure the exact adapter contract.

Every evaluation runs the actual command shape below, with the generated project's exact bytes recorded:

```sh
dotnet msbuild FRESH/CASE/ExternalConsumer.csproj -nologo -verbosity:quiet -getProperty:RPFEnableMedia,RPFEnableViewport3D,RPFEffectiveBackend,DefineConstants,RPFVersion,TargetFramework,NETCoreSdkVersion,MSBuildVersion,MSBuildSDKsPath -getItem:PackageReference,Compile
```

Eight negative native-input checks invoke genuine targets. They require nonzero exit and the expected actual diagnostic: absent/unsupported RID (`RPF0100`), absent/empty notices (`RPF0101`), absent enabled engines (`RPF0102`), an explicitly missing dependency with both engines disabled (`RPF0103`), and each real adapter project's absent engine input (`RPF0104`). The runner copies the exact repository MIT LICENSE only to reach the later negative target branches; this copy is explicitly **not** a configuration-specific engine notice set or a positive payload. It creates no `.so`, `.dll`, `.dylib`, placeholder engine, test-native substitute or fake positive control.

```sh
dotnet msbuild FRESH/CASE/ExternalConsumer.csproj -nologo -verbosity:quiet -target:RPFValidateOptionalNativeAssets
dotnet msbuild SOURCE/src/RPF.Media.Rust/RPF.Media.Rust.csproj -nologo -verbosity:quiet -target:RequireOptionalNativeInputs -property:TargetFramework=net10.0 -property:RPFOptionalNativeAssetsRoot=FRESH/missing-native-root
dotnet msbuild SOURCE/src/RPF.Viewport.Rust/RPF.Viewport.Rust.csproj -nologo -verbosity:quiet -target:RequireOptionalNativeInputs -property:TargetFramework=net10.0 -property:RPFOptionalNativeAssetsRoot=FRESH/missing-native-root
```

For an optional positive check, root must supply real selected-RID media and viewport engines plus their actual notices/provenance directory. Append `ACTUAL_NATIVE_ROOT ACTUAL_NOTICES_ROOT RID` to the tool invocation. An optional seventh argument is a JSON array of absolute, actual extra dependency paths; those files become explicit `RPFOptionalNativeDependency` items. The runner does not infer linked dependencies from filenames or certify their completeness.

```sh
dotnet SDKVerificationRunner.dll SOURCE FRESH GUARDS /absolute/reviewed-native /absolute/configuration-notices linux-x64 /absolute/dependency-paths.json
```

The positive child invokes the real `RPFValidateOptionalNativeAssets` target with `-getItem:Content`. It verifies exact engine/dependency/notice items, actual file SHA-256/length, destination metadata and `PreserveNewest` output/publish metadata; supplied input hashes are compared before and after validation. It **does not** prove output/publish copying, native ABI/load correctness, actual media/viewport behavior, license validity, hardware access or another platform/RID. Those require separate real gates. Without supplied positive inputs, the receipt explicitly records the positive check as not requested, never passed.

Each child has a 120-second exit deadline, followed by bounded process-tree termination and stream collection if needed. Timeout fails. The fresh output retains every exact command, generated external project, full stdout/stderr, actual exit, expected negative diagnostic, source/config hashes and tool binary identity. `receipt.json` remains a failed receipt when any command or assertion fails. Negative checks are successful verification of real rejections, not passing builds. No measured speed, new native build or publication result is claimed by this stage.
