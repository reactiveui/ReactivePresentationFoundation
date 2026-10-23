# Raspberry Pi OS browser test environment

This procedure prepares a 64-bit Raspberry Pi OS desktop environment for the RPF browser. No Raspberry Pi is currently available for this work, so hardware rendering, audio, video and scrolling remain unverified. Windows, Ubuntu WSL, an ARM container, and QEMU are useful development environments but do not reproduce the Pi display driver and media path.

## Provision the target

Use Raspberry Pi Imager to install **Raspberry Pi OS (64-bit)** with the desktop on a supported Pi 3, 4 or 5. The current official documentation describes Raspberry Pi OS as Debian Trixie based; record the exact image version and image SHA-256 used. Lite lacks a desktop and is unsuitable for the interactive acceptance run. Select a user, Wi-Fi/network configuration and optional SSH public key in Imager. Keep the default graphics driver, connect a display and audio output, and sign into the desktop as the same user that runs the browser.

Install the .NET SDK version required by `global.json` for Linux ARM64 and Rust/rustup using their official installation instructions. Clone this repository on the Pi at a known revision. The utility does not install those SDKs or rewrite the SDK pin. Allow enough storage and memory for Servo's Rust/C++ build; compiling it directly on a Pi can be expensive. Record any swap configuration, cooling and throttling because they affect performance.

## Check and prepare

Inspect the generated environment script on any OS, including a development machine
without a Raspberry Pi:

```bash
dotnet run tools/RaspberryPiEnvironment.cs -- --help
dotnet run tools/RaspberryPiEnvironment.cs -- plan --for prepare --install-dependencies
```

`--help` exits successfully. `plan` prints the shell script for the selected
action (`check`, `prepare`, or `run`) and does not start a local or remote process.
Preparation is the default plan. Add `--install-dependencies` to include the
APT installation commands in a preparation plan. For a run plan, place the
application and its arguments after `--`. A printed plan is an inspection aid,
not a Pi check or hardware test result. Planning does not install dependencies,
write evidence, or contact an SSH host.

Run these commands from the repository root **on the Pi**:

```bash
dotnet run tools/RaspberryPiEnvironment.cs -- check --evidence artifacts/pi/check.json
dotnet run tools/RaspberryPiEnvironment.cs -- prepare --install-dependencies --evidence artifacts/pi/prepare.json
```

`check` refuses a non-ARM64 kernel, 32-bit userspace, missing Raspberry Pi device-tree model, or a missing Raspberry Pi archive origin. Archive metadata is an operational check, not cryptographic proof of the OS image; preserve the original image checksum as provenance. It captures OS, kernel, toolchain, session, GPU and audio observations. Missing optional diagnostic programs appear in the transcript; diagnostic presence is not an acceptance result.

`prepare` optionally installs the listed APT build/media dependencies, publishes the Native AOT C# `rpf-native` geometry library and builds Rust `rpf-window` with its lockfile, stages ARM64 native libraries, then invokes the existing pinned Servo 0.7 engine and `rpf-servo` adapter helpers. The engine helper selects Rust 1.97.1 and the audited upstream revision. Servo media needs the GStreamer build feature and runtime plugins; the helper enables `servo/media-gstreamer` and `servo/webgl`. This utility records APT package versions, shared-library hashes and `ldd` output. Package repositories can change: preserve these records and the exact checkout to reproduce a run. Installation uses `sudo` and may request a password on a local terminal; configure appropriate noninteractive authorization before SSH preparation.

Preparation does not publish an application. Publish the intended sample or acceptance app for `linux-arm64`, ensuring its output includes SkiaSharp 4.153.1 Linux ARM64 and HarfBuzz native assets along with the first-party native/window libraries, Servo engine and Servo adapter. Verify `ldd` for every deployed `.so` reports no missing libraries. Inspect the publish output rather than copying x64 libraries from a Windows or WSL build. The relevant rendering project already references the Skia Linux native package.

For an already provisioned Pi, Windows can dispatch the same preparation over SSH:

```powershell
dotnet run tools/RaspberryPiEnvironment.cs -- check --host tester@raspberrypi --repo /home/tester/ReactivePresentationFoundation --evidence artifacts/pi/remote-check.json
dotnet run tools/RaspberryPiEnvironment.cs -- prepare --host tester@raspberrypi --repo /home/tester/ReactivePresentationFoundation --install-dependencies --evidence artifacts/pi/remote-prepare.json
```

SSH uses existing keys and known-host configuration, requires a remote clone and an absolute `--repo`, and never uploads files. JSON/log evidence is written on the invoking computer. A plain SSH session generally lacks the desktop environment; run interactive acceptance from a terminal inside the Pi desktop. The utility requires display environment variables for `run`; those variables alone do not prove access to the compositor. It does not enable X forwarding or assume a display/socket/audio session.

## Run and retain evidence

Launch the published acceptance application from the Pi desktop using its explicit executable and arguments:

```bash
dotnet run tools/RaspberryPiEnvironment.cs -- run --evidence artifacts/pi/browser.json -- /absolute/publish/BrowserAcceptance
```

The command is passed as quoted arguments rather than evaluated shell syntax. `run` records its exit code and transcript; a zero exit means the command completed. The JSON deliberately keeps `physicalGpuMediaVerified=false`. No hardware pass is inferred from a software renderer, successful native build, installed codec, or engine test. Every mode has a timeout; SSH timeout terminates the local client, so inspect the remote host for surviving build/application children before another run.

For physical acceptance retain: board model/RAM, OS image checksum, checkout revision, published library hashes, renderer/device output (identify software rendering such as llvmpipe), display resolution/session, browser backend, and test content URLs/hashes. Record visible rendering and input, a long-page scrolling recording with measured frame pacing, WebGL result/renderer, video playback and audible audio using known local fixtures. Include keyboard/pointer focus, navigation/back/forward, sizing and tab lifetime. Separate observed failures and unsupported features from passing checks. Engine automation can verify DOM and events; it cannot certify HDMI audio or physical presentation.

## Sources

- [Raspberry Pi OS introduction](https://github.com/raspberrypi/documentation/blob/master/documentation/asciidoc/computers/os/rpi-os-introduction.adoc): OS base, Imager, desktop/Lite and architecture choices.
- [Servo embedding overview](https://book.servo.org/embedding/overview.html): GStreamer feature and resource requirements for embedders.
- [Servo Linux build instructions](https://book.servo.org/building/linux.html): Linux dependency guidance; Raspberry Pi OS package names and ARM64 build success must be verified on the target.
