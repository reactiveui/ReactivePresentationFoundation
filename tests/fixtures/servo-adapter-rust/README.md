# Preserved Rust Servo adapter oracle

These seven modules and Cargo inputs are the unchanged first-party adapter sources before the Native AOT C# migration on 23 October 2026. They build only the differential test oracle; production uses `native/rpf-servo/Rpf.Servo.csproj`.

Run `validation/ServoNativeAot/Build-Oracles.ps1` from the repository root on Windows x64 to compile this oracle and the deterministic C engine fixtures. See `validation/ServoNativeAot/README.md` for the TUnit checks. The upstream Servo engine and its Rust extensions are separate dependencies.
