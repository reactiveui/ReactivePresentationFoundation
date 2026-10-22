# Releasing Reactive Presentation Foundation

The manually dispatched `BuildDeploy` workflow releases from an optional `sourceRef`
(branch, tag, or commit). It resolves that ref to a commit SHA once and pins every
subsequent checkout to that SHA. The repository uses the .NET SDK in `global.json`
(currently 11.0.100-rc.2.26504.105), the root `RPF.slnx`, and a MinVer minimum of 0.1.

Choose `patch`, `minor`, or `major` and `none`, `alpha`, `beta`, or `rc`. The C#
release helper takes the greater of the highest stable `vX.Y.Z` tag and `0.1.0`,
then applies the requested increment. Consequently the first patch release is
`0.1.1`. Prerelease numbers increment for the same version and channel. Existing
tags cannot be released again. Release runs are serialized.

The reusable Portable SDK workflow builds the Rust core/window pair and first-party
Servo adapter on all six desktop targets. Each build and sample/test gate uses a
matching native runner:

| OS | x64 RID | ARM64 RID |
| --- | --- | --- |
| Windows | `win-x64` | `win-arm64` |
| Linux | `linux-x64` | `linux-arm64` |
| macOS | `osx-x64` | `osx-arm64` |

The runner labels are listed in GitHub's [hosted runner reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners).

Linux also runs the opt-in native X11 event-capture regression separately on each
managed runtime, using an isolated virtual display and the XTest runtime library.

Packing requires all twelve core/window libraries and all six adapters, validates
source fingerprints, binary hashes and architecture, and copies verified inputs
into an isolated package snapshot. With the foundation migration it produces twenty-two NuGet packages with managed
.NET 8–11 runtime assets and compiler tooling for .NET 10/11. All six hosts build,
publish and run the TUnit and unchanged-source sample fixtures against that exact
package set. Signing waits for every gate to finish successfully. This workflow
configuration is not evidence that those hosts have executed successfully; local
verification currently covers Windows x64 and Linux x64, with macOS and ARM64
execution pending. External Servo engine binaries are not bundled; the current
verified integration engine is Linux x64. Mobile and WebAssembly experiments are
outside this desktop release matrix.

The [Manipulations package integration record](validation/manipulations-package-integration-2026-10-17/README.md) retains the actual twenty-one-package version-525 Linux partial-native pack, 50/50 CLI cases and the complete sixty-case consumer/evaluation profile. Its 100% line/branch result covers selected changed tool code only. The pack used dirty integration source at recorded HEAD `388b28294157256545a5d814bfa822e905642d17`; it is not a commit-only provenance or signing/release claim. Windows/full SDK, complete native assets, signing/trust and publication gates remain HOLD.

## Certum and NuGet configuration

Configure the GitHub `release` environment and its approval rules as appropriate.
The workflow preserves the existing secret names:

| Secret | Purpose |
| --- | --- |
| `CERTUM_USER_ID` | Certum account identifier passed directly to SafeSign |
| `CERTUM_OTP_URI` | Certum TOTP seed or OTP URI passed directly to SafeSign |
| `CERTUM_CERT_FINGERPRINT` | SHA256 fingerprint of the expected signing certificate |
| `NUGET_USER` | NuGet account for OIDC trusted publishing |

Configure the NuGet trusted publisher for this repository's `BuildDeploy.yml` and
the `release` environment. No long-lived NuGet API key is required. The login
action supplies a short-lived publishing token after signature verification.

NuGet publication is disabled by default through the `publishNuget` dispatch
option. Until NuGet trusted publishing is enabled, leave this option unchecked.
The default run signs and verifies the packages and uploads the `signed-nuget`
GitHub Actions artifact, without requesting NuGet credentials, uploading to NuGet
or creating a tag or public release. Enable publication only after configuring
the NuGet publisher. The independent `createGitHubRelease` option is also disabled
by default and can explicitly create a tagged GitHub release from the signed set.

`setup-safesign` restores SafeSign 1.0.0 from `.config/dotnet-tools.json`.
`tools/Release.cs` signs first-party PE payloads and packages sequentially through
SafeSign's direct Certum cloud provider, using SHA256 and an RFC3161 timestamp.
It verifies every package against the configured certificate and removes extracted
payload files even on failure. Package identities and their planned version are
checked before signing, publication, and release creation. Signing no longer
requires a desktop application, signing container, Java signer or PKCS11 middleware.

When enabled, publication downloads the immutable `signed-nuget` artifact and verifies the full
set again. When `createGitHubRelease` is enabled, the workflow verifies signatures
again and creates a tag and GitHub release at the verified source SHA, attaching
the signed packages. With publication enabled this waits until every NuGet push
succeeds. A failed publish can leave some packages uploaded; rerunning the
failed jobs uses `--skip-duplicate` to finish the same immutable set. A failure
during GitHub release creation can leave its tag or draft release requiring
inspection before retrying.

The WPF facade public-sign keys define the assembly identities used for binding.
Certum signs first-party managed DLLs under `lib/` and `tools/`, plus Windows native
`rpf_native.dll`, `rpf_window.dll` and `rpf_servo.dll`, with Authenticode before author-signing the
NuGet packages. The helper checks that assembly names, versions, module IDs,
public keys, and strong-name signature bytes remain identical after signing.
`osslsigncode` verifies each PE's signature, trust, timestamp, and expected SHA256
leaf certificate hash before publishing. Third-party dependencies retain their
existing signatures. Linux and macOS native libraries are protected by the NuGet
author signature and do not receive Windows Authenticode signatures.

## IDE plugin archives and author verification

After the package verification/signing gates, the workflow builds the VS Code and
Rider plugins from the same pinned source SHA at the planned release version.
The [plugin release helper](../tools/PluginRelease.cs) validates their package
identities, version metadata, bundled host and canonical branding before signing.
The compiler is bundled tooling and has no separate NuGet release identity. The planned twenty-two-package set adds `RPF.WindowsBase.Canonical`, keeps `RPF.WindowsBase` as a legacy shim and makes `RPF.WindowsBase.Facade` dependency-only. It includes the optional `RPF.Ribbon` value/converter/enum package and the BCL-only `RPF.Input.Manipulations` Manipulator2D package. Ribbon UI and manipulation/inertia processors remain outside their implemented scope.

The plugin job uses the existing Certum secret names with the SafeSign provider.
Managed C# adapters preserve the native JetBrains ZIP signature and detached VSCE
CMS signature formats. It publishes a separate `signed-plugins` artifact:

| Output | Verification |
| --- | --- |
| `rpf-xaml-designer-VERSION.vsix` | VS Code package with a regenerated VSCE content manifest |
| VSIX `.manifest` and `.p7s` | Detached CMS author signature binds the manifest to the configured Certum certificate; verification regenerates and compares the manifest |
| `rpf-rider-VERSION.zip` | Native JetBrains plugin ZIP signature, verified with the expected author certificate |
| `author.crt` | Author certificate used with the configured SHA256 certificate fingerprint |

A Certum author signature is independent of **VS Code Marketplace verification**.
Marketplace trust is service-issued; an ordinary Certum certificate cannot confer
it. The detached CMS signature provides independently verifiable author
provenance for the VSIX and is not a claim that VS Code will display a
Marketplace-verified badge for an install-from-file extension.

The release job downloads both immutable artifacts and reverifies them before
creating the optional tagged GitHub release. It attaches the plugin archives and
verification files in addition to the signed NuGet packages. Both gates must
succeed; merely building an archive does not establish that it was signed or
that a plugin passed native UI tests on every OS/architecture. The workflow
configuration is not evidence of a successful live Certum execution.

Install the VSIX using VS Code's **Extensions: Install from VSIX** action; install
the Rider ZIP using **Settings | Plugins | Install from Disk**. See the
[consumer designer guide](consumer/designers-and-mobile.md) and
[plugin guides](../Plugins/README.md) for prerequisites, capabilities and limits.
Marketplace publication is not enabled by this workflow.

Credential-free checks use `dotnet run tools/PluginRelease.cs -- self-test DIRECTORY VERSION`.
They exercise local format signing/verification and tamper rejection with a test
certificate; they do not authenticate to Certum, establish production author
trust or publish an extension. Build/verify source commands and dependencies are
defined by the helper and workflow.

## Credential-free runtime verification

`SigningRuntime` restores the pinned SafeSign tool, builds the release drivers,
runs the managed signing TUnit tests, and exercises both plugin signature formats
and tamper rejection with an ephemeral local certificate. It does not authenticate
to Certum. Changes to the signer setup, adapters or tests trigger this workflow. Manually dispatching
`SigningRuntime` is safe without release secrets; manually dispatching
`BuildDeploy` signs and uploads verified NuGet packages and IDE plugin archives as separate GitHub Actions artifacts.
NuGet publication requires the explicit `publishNuget` option; tag and GitHub
release creation requires `createGitHubRelease`.

The managed provider and CLI are supplied by [SafeSign](https://github.com/glennawatson/SafeSign)
under the MIT license. Plugin signatures retain their existing certificate lifetime
policy and are not RFC3161 timestamped. Node remains necessary for VSCE manifests;
Java is required only by the Rider plugin build.

The [foundation migration](foundation-ownership.md) is installed in the main working tree and passes its separately pinned managed package and final changed-tool gates. Actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. Its eight runtime packages plus the ninth SDK package are not a complete twenty-two-package native release; the recording-runner pack-loop tests produce no packages. Historical twenty-one-package receipts retain their frozen actors and counts.
