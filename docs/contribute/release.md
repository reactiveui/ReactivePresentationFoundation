# Release RPF

A release signs the RPF packages and editor plugins and, when you ask it to, publishes them. The `BuildDeploy` workflow on GitHub does the work. A maintainer starts it by hand.

## Start a release

1. Open the `BuildDeploy` workflow on GitHub and choose **Run workflow**.
2. Optionally enter a `sourceRef`: a branch, a tag or a commit. The workflow turns it into one commit and uses that commit for every step.
3. Choose the size of the version change: `patch`, `minor` or `major`.
4. Choose the release stage: `none`, `alpha`, `beta` or `rc`.
5. Leave `publishNuget` and `createGitHubRelease` off unless you mean to publish.

With both options off, the workflow signs the packages, checks them, and uploads them as the `signed-nuget` artifact. It publishes nothing and creates no tag.

## How the version is chosen

The workflow finds the highest stable tag of the form `vX.Y.Z`. It uses that version or `0.1.0`, whichever is greater. It then applies the change you chose. The first patch release is `0.1.1`.

A release stage adds a number that goes up for each release of the same version and stage. You cannot release a tag that already exists. Releases run one at a time.

## What the workflow checks before it signs

- It packs every package once.
- It builds, publishes and tests the sample applications against those packages on six targets:

  | Operating system | x64 | Arm64 |
  | --- | --- | --- |
  | Windows | `win-x64` | `win-arm64` |
  | Linux | `linux-x64` | `linux-arm64` |
  | macOS | `osx-x64` | `osx-arm64` |

- It publishes the core tests as Native AOT programs on Linux x64 and runs them.

Signing starts only after all of these checks pass.

The workflow does not include the Servo browser engine or its libraries. See [web browser engine](../platform/web-browser-engine.md).

## Set up signing and publishing

Create a GitHub environment named `release` and set its approval rules. Add these secrets:

| Secret | What it is for |
| --- | --- |
| `CERTUM_USER_ID` | The Certum account that signs |
| `CERTUM_OTP_URI` | The one-time password seed for that account |
| `CERTUM_CERT_FINGERPRINT` | The SHA256 fingerprint of the signing certificate the workflow expects |
| `NUGET_USER` | The NuGet account used for trusted publishing |

Trusted publishing lets NuGet accept a package from this workflow without a stored key. Set up the trusted publisher on NuGet for this repository's `BuildDeploy.yml` and the `release` environment. Leave `publishNuget` off until you have done this.

## How signing works

`tools/Release.cs` signs with SafeSign, a .NET signing tool, through Certum's cloud service.

1. It checks each package name and planned version.
2. It signs RPF's own assemblies inside each package.
3. It signs each package.
4. It checks every signature against the expected certificate.
5. It confirms that signing changed nothing else in each assembly.

Libraries from other projects keep their own signatures.

## Publish

When `publishNuget` is on, the workflow downloads the signed packages, checks them again, and pushes them to NuGet.

When `createGitHubRelease` is on, the workflow creates a tag and a GitHub release at the same commit and attaches the signed packages. If `publishNuget` is also on, it waits until every package is on NuGet.

## Recover from a failed release

- **Some packages reached NuGet and some did not.** Run the failed jobs again. The workflow skips the packages that NuGet already has.
- **The GitHub release failed part way.** Check for a tag or a draft release that the failed run left behind. Remove it before you try again.

## Editor plugins

After the packages pass, the workflow builds the Visual Studio Code plugin and the Rider plugin from the same commit, at the same version. It signs them and uploads them as the `signed-plugins` artifact:

| File | What it is |
| --- | --- |
| `rpf-xaml-designer-VERSION.vsix` | The Visual Studio Code plugin |
| The `.manifest` and `.p7s` files | A list of the plugin's contents and a signature over that list |
| `rpf-rider-VERSION.zip` | The Rider plugin, signed in the JetBrains format |
| `author.crt` | The certificate that signed both plugins |

The signature proves who built the plugin. It does not make Visual Studio Code show a Marketplace "verified" badge. Only the Marketplace can give that badge.

To install a plugin, see [editors and designers](../getting-started/editors-and-designers.md).

## Check signing without the real certificate

This command signs and checks both plugin formats with a test certificate. It does not contact Certum.

```sh
dotnet run tools/PluginRelease.cs -- self-test DIRECTORY VERSION
```

The `SigningRuntime` workflow runs the same kind of check on GitHub. You can start it without any release secrets.
