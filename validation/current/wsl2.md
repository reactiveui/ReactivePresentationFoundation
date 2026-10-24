# Fedora 45 KDE WSL2 validation

Validation date: 24 October 2026. This record replaces Ubuntu as the requested
Linux validation environment; it does not certify physical Linux hardware parity.

## Distribution and preservation

- Distribution: `RPF-Fedora45`, WSL version 2, VHDX at
  `D:\WSL\RPF-Fedora45\ext4.vhdx` outside the repository.
- Official image: [Fedora WSL Base 45 Beta 1.3 x86_64](https://dl.fedoraproject.org/pub/fedora/linux/releases/test/45_Beta/Container/x86_64/images/Fedora-WSL-Base-45_Beta-1.3.x86_64.wsl).
  Parent verified SHA256 before installation:
  `5bcefd233ca85b54085973972bfbb0e91500a20028bd6f185984c7682cc73e65`.
- `/etc/os-release`: Fedora Linux 45 (WSL Prerelease), `VERSION_ID=45`,
  `RELEASE_TYPE=development`. This is the published beta image, not a claim that
  Fedora 45 final media were installed.
- SDK, NuGet cache and isolated-source migration completed before retiring the
  original Ubuntu distributions. The validation agent independently matched SDK
  executable and a built Core test assembly SHA256 across the migration. The
  interrupted Ubuntu build is not Fedora test evidence.
- The obsolete `Ubuntu` and `RPFLocal` distributions were then unregistered;
  `RPF-Fedora45` is the sole remaining distribution and the default. The loose
  nested Git checkout under `artifacts/local-linux/workspace` was preserved.
- WSLg inventory on this host: 1.0.73.2; Wayland socket
  `/mnt/wslg/runtime-dir/wayland-0`, X11 socket `/mnt/wslg/.X11-unix/X0`,
  PulseAudio RDP sink/source and `PulseServer`. Socket presence alone is not an
  application rendering or audio playback test.

## Reproduction

Run [SetupWsl2.sh](../SetupWsl2.sh) as root inside the intended, already imported
Fedora 45 distribution. It installs the full KDE desktop environment using DNF5
plus compiler/AOT, private Wayland/X11, Vulkan software rendering, media, GTK and
font prerequisites. It neither imports nor unregisters distributions, changes the
Windows default distribution, nor starts a display manager. DNF5 initially reports
5.4.3.0. A dedicated local `rpf` user (UID1000) is the WSL default user;
`wsl --manage RPF-Fedora45 --set-default-user rpf` succeeded without restarting
the distribution. Provision explicitly with `wsl -d RPF-Fedora45 -u root` and run
tests as `rpf`; no password was assigned. A root full-suite attempt exposed the
expected DAC permission bypass and was stopped. Its results do not certify normal
user file-permission semantics. The validation agent reruns the suite as `rpf`
using narrowly scoped traversal ACLs and user-owned source/cache paths.

The first native dependency transaction failed before changing packages because
Fedora 45 supplies individual `xdpyinfo`/`xprop`/`xwininfo` packages and KDE already
uses `pipewire-pulseaudio`. The helper uses those actual packages; it does not use
`--skip-broken` or `--skip-unavailable`. Base provisioning does not erase packages; the explicitly approved `--full-codecs` option uses a reviewed FFmpeg component swap with `--allowerasing`. The corrected complete
helper exited successfully. Logs remain `/root/rpf-fedora-provision.log` and
`/root/rpf-fedora-provision-retry.log` inside Fedora.

## Executed route probes

| Route | Actual result |
| --- | --- |
| KDE | `kwin-6.7.5-1.fc45`, `plasma-workspace-6.7.5-2.fc45`; non-root `rpf` ran KWin `--virtual --width 1280 --height 720 --socket rpf-kwin`, `wayland-info` connected, Plasma remained alive after 12 seconds and `org.freedesktop.DBus.Peer.Ping` on `org.kde.plasmashell` returned successfully. |
| Wayland | Weston `15.0.1-3.fc45`, private headless Pixman renderer; socket created, `wayland-info` reported `wl_compositor` v5 and `xdg_wm_base` v5. |
| X11 | Xvfb `21.1.25-2.fc45`, isolated `:91`, `xdpyinfo` reported 1280x720 and `XTEST`. |
| D-Bus | Private `dbus-run-session`; `org.freedesktop.DBus.ListNames` returned actual bus names. |
| Vulkan | Explicit Mesa Lavapipe ICD; `vulkaninfo --summary` reported CPU `llvmpipe (LLVM 23.1.2, 256 bits)`, Mesa 26.2.5, Vulkan API 1.4.354. |
| Media | `ffmpeg-free-9.0.2-2.fc45`; generated one second of FFV1 video plus PCM audio in Matroska, then decoded both to the null output; both commands exited zero. |
| Audio transport | `pactl info` connected to WSLg PulseServer, protocol35, server17.0-25-gc3305, RDPSink/RDPSource. This verifies transport availability, not physical speaker playback or latency. |
| Fonts | `fc-match sans-serif`, `fc-match :lang=ja` and `fc-match emoji` resolved Noto Sans Regular, Noto Sans CJK JP and Noto Color Emoji COLRv1 respectively. DejaVu and Liberation also installed. |
| Toolchain | Clang23.1.4, GCC16.2.1, Cargo1.99.1, CMake/pkgconf/OpenSSL/zlib development packages installed. Actual .NET Native AOT publishing belongs to the separate Linux validation receipt. |
| .NET | `/root/dotnet-11rc2/dotnet`: SDK11.0.100-rc.2.26504.105; Microsoft.NETCore.App and AspNetCore.App10.0.13 plus11.0.0-rc.2.26504.105. ICU78.3-8.fc45 installed; runtime inventory executed successfully. |

The machine-local `/home/rpf/rpf-env.sh` selects the SDK and explicit software Vulkan
ICD; font/media prerequisites remain system packages. The maintained
[RunLinuxSession.sh](../RunLinuxSession.sh) starts private KWin, Xvfb and D-Bus
around a supplied command, and preserves unique per-run logs. Use as `rpf`:

```sh
source /home/rpf/rpf-env.sh
bash validation/RunLinuxSession.sh <command> <arguments...>
```

The wrapper sets `WAYLAND_DISPLAY`, `DISPLAY`, `XDG_RUNTIME_DIR`,
`GDK_BACKEND=x11`, `RPF_FILE_DIALOG_NATIVE_TESTS=1`, software Mesa and the external
Servo engine/alias paths. This enables the compositor and GTK native tests that
otherwise skip. Xvfb uses Linux abstract sockets because WSLg owns the shared
`/tmp/.X11-unix` directory; it opens no TCP listener. KWin/Xvfb/D-Bus startup
and client readiness passed using this maintained launcher. The original private
Weston/Xvfb/D-Bus probes were repeated successfully as
UID1000; `/etc/passwd` was correctly unwritable to that user. Source the environment
before starting the private D-Bus session so it inherits the user's runtime
directory. User route logs: `/home/rpf/rpf-weston.log`,
`/home/rpf/rpf-wayland-info.txt`, `/home/rpf/rpf-xdpyinfo.txt`. Initial root setup
probe logs remain `/root/rpf-route-probe.log` and `/root/rpf-kwin-probe.log`;
KWin/Plasma detail logs are `/home/rpf/.local/state/rpf/`.

## Optional engine preservation

Current media and Viewport3D providers are managed; media needs the installed
FFmpeg shared libraries and viewport needs no legacy Rust engine. The genuine
cached external Servo engine was preserved outside cleanup candidates at
`/opt/rpf-native/linux-x64/libservo_capi.so` (163,062,136 bytes), with its original
`provenance.txt`:

```text
SHA256 cddf6b3f95cce1899f64647836b11a2b6e4e350769b05d852da3117cb9cef288
Servo v0.7.0 revision aac43a3f31a259f04a574f5ec4e959c943ad7cc7
Build features servo/webgl,servo/media-gstreamer; Rust1.97.1
```

`file` confirms ELF64 x86-64; exported `rpf_servo_engine_*` symbols exist and
`ldd` reports no missing dependencies in Fedora. A separate hardlink
`libservo_capi-alias.so` supports the engine alias regression. These inventory
checks do not replace the real engine tests. Historical adapter/manifest and old
viewport dependency notices were archived under `/opt/rpf-native/historical-*`;
they are not selected by the current managed providers. No Servo redistribution
notice bundle existed beside the cached engine; its original provenance explicitly
requires a separate dependency/license review before distribution. This local
integration preservation does not grant distribution approval.

## Scope limits

KWin/Plasma were exercised as a private virtual session, not a physical KDE login.
Its logs include unavailable PipeWire screencast, portal/FUSE and repeated Bluez
activation diagnostics. Basic compositor/client connection and Plasma D-Bus
responsiveness succeeded; those diagnostics are not hidden or claimed resolved.
Software Vulkan, Pixman and WSLg do not establish native GPU/display/input/device
parity, hardware video decode, real sound synchronization or all codec support.
The full TUnit, real Servo and Native AOT execution results are recorded by the
separate Linux validation agent; installing dependencies alone is not a suite pass.
`bash -n` passed for the setup/environment/session scripts, and `dnf check` exited
zero with no dependency diagnostics after provisioning.

## Approved codec and localhost follow-up

The user explicitly approved RPM Fusion **free** codec support. Run the reproducible
helper as root with `bash validation/SetupWsl2.sh --full-codecs`; without that option
it does not enable an additional repository. `rpmfusion-free-release-45-0.2` was
installed from the official RPM Fusion HTTPS mirror. The reviewed FFmpeg swap
removed eight Fedora FFmpeg components and installed seven codec-complete
components/dependencies, including `ffmpeg-9.0.2-1.fc45`, `ffmpeg-libs`, x264 and
x265 libraries. No KDE desktop package was removed. Reapplying the already
installed KDE environment also resolved its newly available optional free-repository
media dependencies, including GStreamer freeworld/ugly plugins and libheif
freeworld; DNF performed its declared compatible libheif replacement. Nonfree
repositories were not enabled. DNF verified the codec package signatures using
RPM Fusion's free key `E9A491A3DE247814E7E067EAE06F8ECDD651FF2E`.

`ffmpeg -encoders` now reports `libx264` and `libx264rgb`. The unchanged current
Media.Decoder suite subsequently executed **13/13 cases on each TFM, zero skips**,
using independently generated H.264/AAC fixtures. Its initial six skips per TFM
were an encoder setup limitation and are not retained as the final codec result.

The HTTP-engine failures exposed a separate mirrored-WSL routing defect. Its
priority-1 routing tables forwarded TCP localhost through `loopback0` toward the
Windows host before Linux's priority-2 local table. A live Linux listener remained
open, but a native connection to its exact port received `ECONNREFUSED`; a separate
unprivileged Python localhost control also failed. A temporary localhost-only
firewalld allowance did not fix the control and was removed. No firewall was
disabled or weakened.

The helper now installs and enables `rpf-wsl-localhost-route.service`, with an
idempotent `/usr/local/sbin/rpf-wsl-localhost-route` helper. It adds only
`ip -4 rule add priority 0 to 127.0.0.0/8 lookup local` when the mirrored `loopback0`
interface exists. This restores ordinary Linux IPv4 localhost destinations;
non-local destinations and firewall policy remain untouched. Access Windows host
services through an explicit host address rather than relying on localhost
redirection in this configured Linux environment. Disabling/stopping the service
removes the exact rule. Two repeated helper calls left one rule; the service is
both enabled and active. The independent unprivileged localhost control then
passed, and the same previously failing real Servo HTTP/header case passed **1/1**
in 2.1 seconds without changing its success assertions or browser behavior.

Later WSL starts emitted `Failed to configure network (networkingMode Nat), falling
back to networkingMode VirtioProxy`; the actual `wslinfo --networking-mode` query
reported `virtioproxy`. The active `loopback0` forwarding rules and the local-range
override were inspected directly. The routing correction therefore responds to
the observed forwarding policy rather than assuming a configured mode name.
These startup diagnostics remain recorded; no Windows global networking settings
were changed by this helper.

Use the tracked `validation/RunLinuxSession.sh` for current live gates. It defaults
to KWin, creates unique preserved runtime/log directories and private D-Bus, and
uses Xvfb's Linux abstract socket instead of WSLg's owned filesystem socket.
Do not re-source an older environment file inside the wrapped command: doing so
would overwrite the wrapper's unique Wayland/runtime variables. Current full test
outcomes and any remaining limits belong in `validation/current/linux.md`.

## Final current-source validation

The normal-user final canonical Linux gate passed 15,985 tests with zero failures
and 22 expected platform/device skips (16,007 total). Both portable SDK application
TFMs passed five smoke checks each, including the final serialized desktop-test
assembly. Current KWin Wayland passed 47 cases per TFM without skips after two
protocol lifetime faults were fixed with deterministic wire regressions.

Fresh genuine Servo engine tests passed 134 per TFM without skips; native media,
full-codec decoder and viewport passed 2, 13 and 46 per TFM respectively. The live
two-process clipboard probe passed on both matching TFMs. Final cleanup safety
passed 22 cases with two explicit Windows-only skips. See [linux.md](linux.md)
for commands, exact source/environment scope, Native AOT evidence and preserved
prior failures. These results exercise software-rendered private WSL/KDE sessions,
not physical GPU/device parity or an interactive physical KDE login.
