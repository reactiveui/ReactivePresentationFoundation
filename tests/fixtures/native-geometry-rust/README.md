# Original geometry ABI oracle

This fixture preserves the original Rust geometry implementation for differential validation of the Native AOT C# library. It is not a production build input.

Build it separately:

```powershell
cargo build --release --manifest-path tests/fixtures/native-geometry-rust/Cargo.toml
$env:RPF_RUST_GEOMETRY_ORACLE = (Resolve-Path tests/fixtures/native-geometry-rust/target/release/rpf_native.dll).Path
dotnet run --project tests/RPF.Native.Tests/RPF.Native.Tests.csproj -c Release -f net10.0 -- --coverage --coverage-settings tests/RPF.Native.Tests/coverage.config --coverage-output-format cobertura
```

On Linux/macOS select `librpf_native.so`/`librpf_native.dylib`. Build and stage the production Native AOT library with `dotnet run tools/Build.cs -- native --rid win-x64` first. The optional oracle test skips when the environment variable is absent. It compares metadata exports, 40,000 finite point cases and 20,000 deterministic raw IEEE-754 argument sets with the actual library through `NativeGeometry`.

The tests also compile the C# export source into the managed test process and call it through unmanaged function pointers. Managed coverage describes that instrumented source counterpart and facade; it does not measure instructions inside the separately published Native AOT DLL.
