# Linux clipboard probe

This helper supplies the two independent native processes required by
`tests/RPF.Clipboard.Tests`. It links the test's nonce-bearing payload and uses
the current `RPF.Platform.Linux` bootstrap, native window host, and public WPF
clipboard API. It does not load a historical clipboard binary.

Run as an ordinary user in a Wayland session that supplies a seat and keyboard
focus. A compositor without an input seat cannot authorize core Wayland
clipboard publication.

```bash
dotnet build validation/LinuxClipboardProbe/LinuxClipboardProbe.csproj -c Release
export RPF_CLIPBOARD_PROBE_PATH="$(pwd)/validation/LinuxClipboardProbe/bin/Release/net10.0/LinuxClipboardProbe.dll"
dotnet test --project "$(pwd)/tests/RPF.Clipboard.Tests/RPF.Clipboard.Tests.csproj" -c Release --report-trx

# The existing test project defaults to net10.0. Match both processes for net11.0.
export RPF_CLIPBOARD_PROBE_PATH="$(pwd)/validation/LinuxClipboardProbe/bin/Release/net11.0/LinuxClipboardProbe.dll"
dotnet restore tests/RPF.Clipboard.Tests/RPF.Clipboard.Tests.csproj -p:TargetFramework=net11.0 -p:TargetFrameworks=net11.0
dotnet test --project "$(pwd)/tests/RPF.Clipboard.Tests/RPF.Clipboard.Tests.csproj" -c Release -p:TargetFramework=net11.0 -p:TargetFrameworks=net11.0 --no-restore --report-trx
```

The test starts `dotnet "$RPF_CLIPBOARD_PROBE_PATH" write <nonce>` and waits for
`READY`. The writer keeps its native window and clipboard owner alive while
pumping events, then exits after receiving `RELEASE` on standard input. A second
`read <nonce>` process retrieves the actual native representations, emits their
base64 bytes, and reports `STANDARD_IMAGE_OK` only after decoding the standard
image. The existing TUnit test compares every representation independently and
checks the writer outlives the reader. Diagnostic output goes to standard error.

The bounded admission pump allows the compositor to deliver window focus and
selection notices. It does not replace a missing seat or synthesize clipboard
contents in the reader. See `validation/current/linux.md` for the actual tested
environment and current outcome.
