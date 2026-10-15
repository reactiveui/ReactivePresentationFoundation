# RPF.Browser.Servo

Portable WebBrowser provider using a first-party Rust adapter and an externally deployed Servo engine. RPF.Sdk selects this provider for portable WPF executable projects by default. Set `RPFEnableWebBrowser` to `false` to omit the reference and automatic registration.

Factory registration does not load native libraries. Creating a WebBrowser backend resolves the engine from `RPF_SERVO_ENGINE_PATH` (an absolute file path), then `runtimes/<current-rid>/native/<engine-library>` under the application directory, then beside the application. The engine filename is `libservo_capi.so` on Linux, `servo_capi.dll` on Windows, or `libservo_capi.dylib` on macOS. Missing engines produce a deployment diagnostic.

Complete release packages require first-party adapters for Windows, Linux and macOS, each on x64 and ARM64. The release workflow builds each adapter on a matching native runner and verifies source provenance, binary digests and architecture before packaging. Local packages made with `--allow-partial-native` contain only their available verified targets. Adapter availability does not establish that a working Servo engine exists for that platform. No external engine binaries are included. The current verified engine integration artifact is Linux x64; Windows, macOS and ARM64 engine integration remain incomplete.

Deploy the ABI-compatible external engine, its native dependencies, resources, licenses, and notices separately. The RPF MIT license covers the first-party managed provider and Rust adapter; it does not relicense Servo or its dependencies. Engine redistribution requires a reviewed dependency and license closure before bundling.

The engine must include RPF's independently written extension exports, including `rpf_servo_engine_capture_live`. The adapter reads each view's painted back buffer synchronously; it does not wait for document screenshot readiness. Rebuild the external integration engine with `dotnet run tools/BuildServoEngine.cs` on the supported Linux build host when upgrading the adapter. A missing required export produces a deployment error.

For development diagnostics, set `RPF_SERVO_DIAGNOSTICS=1` before creating a browser. The engine writes console messages as JSON lines to standard error, tagged with the owning view token. Each view emits at most 128 records, each containing at most 8,192 UTF-8 bytes of message text. Normal operation performs no console formatting or output. Diagnostic text comes from the visited page and should be treated as untrusted; disable this option for routine deployment.

This is an incomplete browser integration. Validate navigation, rendering, input, scripting, and security requirements against your actual deployment. It does not provide Internet Explorer COM compatibility or a general guarantee of WPF WebBrowser parity.
