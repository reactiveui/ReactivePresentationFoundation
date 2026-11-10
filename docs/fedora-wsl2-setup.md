# Fedora 45 KDE testing on Windows

Use the repository-pinned .NET SDK on an x64 Windows machine with current WSL2 and hardware virtualization enabled. If WSL is missing, run `wsl --install --no-distribution` from an elevated terminal, restart Windows when requested, and then run this installer from an ordinary terminal. Do not install Ubuntu for these tests.

The [Windows installer](../tools/Wsl2/SetupWsl2.cs) creates a new named distribution outside the checkout. It refuses existing names, existing installation directories, linked paths, invalid image hashes and output collisions. It does not unregister distributions, shut down other distributions, change the Windows default distribution or edit `.wslconfig`. A failed new installation remains available for diagnosis; the tool never deletes it automatically.

## Create the reference environment

From the repository root:

```powershell
dotnet run tools/Wsl2/SetupWsl2.cs -- --what-if
dotnet run tools/Wsl2/SetupWsl2.cs -- `
  --distro-name RPF-Fedora45-Dev `
  --install-location D:\WSL\RPF-Fedora45-Dev `
  --bundle-path D:\RpfImages\fedora45-kde-rpf.tar
```

The default installation location is `%LOCALAPPDATA%\RPF\WSL\RPF-Fedora45-Dev`. Keep the disk and optional reference bundle outside the repository. Provisioning downloads the full KDE environment and toolchain and requires several GiB of disk space and network traffic. Creating/exporting a reference image requires additional space for the tar archive.

[profile.json](../validation/wsl2/profile.json) pins the official Fedora WSL 45 Beta 1.3 x64 base image by SHA-256 and the repository's .NET 11 RC3 SDK plus .NET 10.0.13 runtimes by SHA-512. The SDK matches the current `global.json`; this is not a claim that final Fedora 45 media were used. If a download mirror returns HTML or different bytes, setup fails before import. Download the same official image separately and pass `--image-path C:\Downloads\Fedora-WSL-Base-45_Beta-1.3.x86_64.wsl` to use a local verified copy.

The original [reference/clone receipt](../validation/wsl2/validation.json) records the historical RC2 profile. RC2 bundles have a different profile hash: use their original repository revision for historical reproduction, or create a fresh RC3 reference bundle for the current revision. The profile consistency test prevents a repository SDK update from silently leaving new WSL installations on the previous SDK.

The Linux helpers install:

- Full Fedora KDE, KWin, private Xvfb/X11 and D-Bus, GTK, fonts, software Vulkan, compiler/Native AOT prerequisites and diagnostic tools.
- RPM Fusion **free** and full FFmpeg with actual H.264/AAC encoding/decoding checks. Running Create authorizes that free repository and the FFmpeg component replacement; no nonfree repository is enabled.
- A normal `rpf` account (UID/GID 1000), no assigned password, owned caches/temp/log directories and the SDK at `/opt/rpf/dotnet`.
- Distribution-local systemd/default-user settings and persistent environment variables. Tests use two logical processors, Mesa software rendering, native file-dialog checks and isolated KWin/X11/D-Bus sessions.
- A localhost-only route service when WSL's `loopback0` forwarding would otherwise intercept Linux localhost. It does not relax firewalld or change host networking settings.

WSL distributions can share Linux networking, so stopping this service or distro leaves the localhost rule in place for other test distributions. VM shutdown clears it. An administrator can explicitly revert it with `/usr/local/sbin/rpf-wsl-localhost-route remove` when no Linux localhost tests are running.

Setup verifies the actual normal-user SDK/runtime selection, package dependencies, native library loading, localhost connection, private displays, D-Bus, software Vulkan and H.264/AAC encode/decode. The JSON inventory remains `/home/rpf/rpf-setup/verification.json`; native-session logs remain under `/home/rpf/rpf-session-logs`. Environment checks do not replace the RPF solution suite, hardware tests or browser engine tests.

## Give other machines exactly the same installed software

Fedora and RPM Fusion repositories change. Two independent Create runs can install different RPM revisions even though their base image and .NET archives are pinned. For identical installed userspace, create **one reference bundle**, then distribute that tar and its `.manifest.json` sidecar through your team's trusted artifact storage. Do not commit the multi-GiB bundle to Git.

Create exports only the freshly provisioned distribution created by that invocation, before a checkout, personal credentials or external engine payloads are added. It resets machine/SSH host identities before export. There is no command to export an existing developer's distribution. The manifest records the image SHA-256, profile SHA-256 and exact sorted installed RPM inventory hash. Its complete JSON software inventory is retained for review.

Obtain the **manifest's SHA-256 through a trusted channel**, separately from the downloaded files. Setup prints that digest when creating the bundle. It is required on import; an unsigned sidecar supplied with an untrusted image is not an authenticity guarantee.

On each other Windows machine, use the same repository revision and profile:

```powershell
$trustedManifestSha256 = 'REPLACE_WITH_THE_64_HEX_DIGEST_FROM_THE_REFERENCE_PUBLISHER'
dotnet run tools/Wsl2/SetupWsl2.cs -- --action Import `
  --distro-name RPF-Fedora45-Dev `
  --install-location D:\WSL\RPF-Fedora45-Dev `
  --bundle-path D:\RpfImages\fedora45-kde-rpf.tar `
  --manifest-sha256 $trustedManifestSha256
```

Import verifies the trusted manifest digest, complete archive hash and profile before registering a distro. It then verifies the installed RPM inventory against the manifest and reruns the native environment probes. It does not run DNF upgrades or reinstall packages. Windows/WSL kernel versions, CPU and physical drivers remain host-dependent and should be recorded with test evidence.

## Develop and test

```powershell
wsl --distribution RPF-Fedora45-Dev --user rpf
```

Inside Linux:

```bash
cd /home/rpf
git clone https://github.com/reactiveui/ReactivePresentationFoundation.git
cd ReactivePresentationFoundation
bash validation/RunLinuxSession.sh dotnet run tools/Build.cs -- verify
```

Use a Linux filesystem checkout rather than building through `/mnt/c` or `/mnt/d`. The environment is loaded for normal `rpf` login shells and by the session wrapper; do not overwrite its private display/runtime variables inside a wrapped command. No passwordless sudo rule is installed. For administration use `wsl --distribution RPF-Fedora45-Dev --user root` explicitly.

The compatible external Servo engine and its reviewed licenses/provenance must be supplied separately. This installer does not redistribute the engine, signing keys, NuGet credentials or Windows developer data. Follow the [browser provider guide](../src/RPF.Browser.Servo/README.md) and [current Linux receipt](../validation/current/linux.md) for browser/clipboard/Native AOT gates and prerequisites beyond the normal solution suite.

Recheck an installed environment without provisioning again:

```powershell
dotnet run tools/Wsl2/SetupWsl2.cs -- --action Verify --distro-name RPF-Fedora45-Dev
```

The standalone installer safety tests use TUnit on both .NET targets:

```powershell
dotnet test --project "$PWD/validation/wsl2/Tests/SetupTests.csproj" -c Release --max-parallel-test-modules 1
```

The [setup validation receipt](../validation/wsl2/validation.json) records a fresh provision, clean reference export and public import: both images passed all 26 environment checks, with the same 2,251-package inventory. The 16 installer safety tests passed, as did 20 consecutive private X11/Vulkan connections and an explicit stale ambient D-Bus address check.

This profile validates software-rendered WSL/KDE routes. It does not certify physical GPU, audio-device or complete WPF/Native AOT parity. See [Microsoft's WSL commands](https://learn.microsoft.com/en-us/windows/wsl/basic-commands) and the [official Fedora beta image page](https://fedoraproject.org/en/misc/beta/) for host and image provenance.
