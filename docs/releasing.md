# Releasing Reactive Presentation Foundation

The manually dispatched `BuildDeploy` workflow releases from an optional `sourceRef`
(branch, tag, or commit). It resolves that ref to a commit SHA once and pins every
subsequent checkout to that SHA. The repository uses the .NET SDK in `global.json`
(11.0.100-rc.1.26425.128), the root `RPF.slnx`, and a MinVer minimum of 0.1.

Choose `patch`, `minor`, or `major` and `none`, `alpha`, `beta`, or `rc`. The C#
release helper takes the greater of the highest stable `vX.Y.Z` tag and `0.1.0`,
then applies the requested increment. Consequently the first patch release is
`0.1.1`. Prerelease numbers increment for the same version and channel. Existing
tags cannot be released again. Release runs are serialized.

The reusable Portable SDK workflow builds all six Rust native assets: `win-x64`,
`win-arm64`, `linux-x64`, `linux-arm64`, `osx-x64`, and `osx-arm64`. Packing requires
every native asset before producing the fifteen NuGet packages. Windows, Linux,
and macOS build, publish, and run the TUnit smoke fixtures against that exact
package set. Signing waits for all of these jobs to finish successfully.

## Certum and NuGet configuration

Configure the GitHub `release` environment and its approval rules as appropriate.
The workflow preserves the existing secret names:

| Secret | Purpose |
| --- | --- |
| `CERTUM_USER_ID` | Certum account identifier, mapped to `CERTUM_EMAIL` for ssign |
| `CERTUM_OTP_URI` | Certum OTP URI, mapped to `CERTUM_OTP` for ssign |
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

The copied `setup-ssign` action installs checksum-verified, pinned ssign and jsign
downloads. `tools/Release.cs` creates a private temporary Linux runtime directory,
signs first-party PE payloads and packages sequentially using the Certum remote
session and an RFC3161 timestamp, verifies every package against the configured
certificate, and removes the session cache even on failure. The fifteen identities and their planned
version are checked before signing, publication, and release creation.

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
`rpf_native.dll` and `rpf_window.dll`, with Authenticode before author-signing the
NuGet packages. The helper checks that assembly names, versions, module IDs,
public keys, and strong-name signature bytes remain identical after signing.
`osslsigncode` verifies each PE's signature, trust, timestamp, and expected SHA256
leaf certificate hash before publishing. Third-party dependencies retain their
existing signatures. Linux and macOS native libraries are protected by the NuGet
author signature and do not receive Windows Authenticode signatures.

## Credential-free runtime verification

`SigningRuntime` builds the release helper and validates the pinned ssign/jsign
installation without authenticating or signing. It also retains the copied
prebuilt Certum runtime check (`ghcr.io/reactiveui/certum-signer:latest`) for the
legacy desktop signing dependencies. The release workflow uses ssign directly,
so that container is a compatibility check rather than a release dependency.
Changes to either setup action trigger this workflow. Manually dispatching
`SigningRuntime` is safe without release secrets; manually dispatching
`BuildDeploy` signs and uploads verified packages as GitHub Actions artifacts.
NuGet publication requires the explicit `publishNuget` option; tag and GitHub
release creation requires `createGitHubRelease`.

The actions and release setup originate from CrissCross under the MIT license;
see `.github/actions/NOTICE.md` for attribution.
