# Servo Native AOT smoke test

This TUnit executable exercises the managed browser bridge against a separately deployed real Servo engine. It verifies native callbacks, red frame pixels, Unicode and embedded-NUL JavaScript results, rejection of shutdown while a view is live, and retained frame ownership after deterministic runtime shutdown. It intentionally requires Native AOT and fails if dynamic code is supported.

Publish and run on a machine with the matching engine dependencies and a usable native display session:

```sh
dotnet publish tests/RPF.Browser.Servo.Engine.Tests/AotSmoke/RPF.Browser.Servo.AotSmoke.csproj -c Release -f net10.0 -r linux-x64 --self-contained true -p:IlcTreatWarningsAsErrors=true
RPF_SERVO_ENGINE_PATH=/absolute/path/libservo_capi.so tests/RPF.Browser.Servo.Engine.Tests/AotSmoke/bin/Release/net10.0/linux-x64/publish/RPF.Browser.Servo.AotSmoke
```

Repeat with `net11.0` for the other runtime target. Do not deploy a historical `rpf_servo` adapter for this test. A passing smoke test proves this Linux browser cohort; it does not establish WPF WebBrowser parity or engine execution on other operating systems.
