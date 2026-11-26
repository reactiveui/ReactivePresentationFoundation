# Managed capture on native Wayland windows

This opt-in TUnit fixture opens real RPF Wayland windows on a private headless
Weston compositor using its supported `--fake-seat` option. It checks that frames
are presented and the managed compatibility capture provider supports temporary
detachment/reattachment, source-qualified cancellation and deactivation, explicit
release, reacquisition, and presentation-source retirement.

Cancellation/deactivation is reported through the public `WindowPointerRouter`
boundary. The fixture does not inject physical pointer input or demonstrate a
compositor pointer grab. The host's native capture capability must be false.

From the repository root in Fedora:

```bash
MinVerVersionOverride=11.0.0 dotnet build validation/MouseCaptureProviderContract/Wayland/Wayland.csproj \
  --artifacts-path /home/rpf/rpf-wayland-capture-artifacts
bash validation/MouseCaptureProviderContract/Wayland/run.sh \
  /home/rpf/rpf-wayland-capture-artifacts /home/rpf/rpf-wayland-capture-results
```

The runner collects TRX, Cobertura coverage and the Weston log. It owns only its
private compositor process. These checks do not establish physical-device,
cross-compositor, macOS, or Native AOT parity.

Verified on 2026-11-26: Fedora 45 under WSL2 kernel
`6.6.87.2-microsoft-standard-WSL2`, .NET SDK `11.0.100`, Weston `15.0.1`.
The current-source build passed with zero warnings/errors and both TUnit cases
passed, with zero skipped. Mtpunittestmcp inspected the collected Cobertura
report: the Linux platform assembly executed 146/545 lines and 36/263 branches.
Coverage describes this focused fixture, not complete platform verification.
Native Windows and macOS were not exercised by this fixture.
