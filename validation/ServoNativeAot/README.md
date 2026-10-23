# Servo Native AOT adapter validation

`tests/fixtures/servo-adapter-rust` preserves the original adapter sources and pinned Cargo inputs before the C# port. Engine extension sources remain in `native/rpf-servo` because they still compile inside the separately deployed Rust Servo engine.

On Windows x64 with Rust and MSVC installed:

```powershell
./validation/ServoNativeAot/Build-Oracles.ps1
dotnet run tools/BuildServoAdapter.cs
dotnet run --project validation/ServoNativeAot/FocusedTests/ServoNativeAot.Tests.csproj -c Release -- --coverage --coverage-output-format cobertura
```

The focused harness links the production provenance tests and loads both actual adapter DLLs through their C ABI. The mock engine implements deterministic callbacks and pixels, lifecycle, resize/history/URL, dialogs and script completion. A separate test creates native OS threads and checks automatic session/runtime destruction on the actual owner thread, then verifies the permanent runtime owner registration prevents reinitialization. Native AOT DLLs remain loaded for process lifetime.

The mock is test code. Its synthetic pixels are not a browser rendering result. These checks establish adapter parity for the exercised ABI paths; they do not establish real Servo rendering or browser compatibility. Real engine tests remain required on each claimed target.

On 23 October 2026, the Windows x64 Native AOT adapter passed 32 focused tests: all 42 original exports, exact Rust/C# ABI transcripts, popup adoption and delayed script callbacks, bounded event overflow/recovery, and automatic cleanup on a native-created owner thread. The fixture deliberately attempts callbacks during both view and runtime destruction. The final staged DLL SHA256 was `C8D88FEB49869C2553D59ADD80674541CFC45987581C2B5F436664A5E3D2FBEB`.

The production adapter statically links a small C lifetime shim. OS TLS destructors release native resources and guard callbacks entirely in native code, because entering managed code after .NET thread teardown is unsupported. Normal adapter behavior and state remain in Native AOT C#; this helper adds no separate runtime library to deploy.

Linux x64 also passed publication and the portable ABI/path-error smoke test. The remaining fixtures are currently Windows-only. On a Linux host with .NET and Native AOT prerequisites installed:

```bash
dotnet publish native/rpf-servo/Rpf.Servo.csproj --artifacts-path /tmp/rpf-servo-linux-check -c Release -r linux-x64 -o artifacts/servo-aot/linux-x64 -p:MinVerSkip=true
RPF_TEST_REPOSITORY="$PWD" dotnet run --project validation/ServoNativeAot/FocusedTests/ServoNativeAot.Tests.csproj --artifacts-path /tmp/rpf-servo-linux-tests -c Release -p:MinVerSkip=true -- --treenode-filter '/*/*/ServoPortableSmokeTests/*'
```

`RPF_TEST_REPOSITORY` supports test executables built outside the checkout. `MinVerSkip` skips only build version calculation for this isolated smoke check; it is unnecessary on a checkout where Git metadata scans are fast. The test retains the loaded AOT module for process lifetime.
