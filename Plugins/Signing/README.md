# Sign and check the plugins

This guide is for people who build plugin releases. It covers building, signing and checking the Rider and VS Code packages.

## What a release contains

- The Rider ZIP, signed with a JetBrains ZIP signature.
- The VS Code VSIX, with a `.manifest` file and a `.p7s` signature file. Keep these beside the VSIX.
- The public certificate, `author.crt`.

Both plugins include the same .NET 10 preview host.

## What the signatures mean

The Rider signature covers the whole ZIP. The VS Code signature shows who built the package. It does not give Microsoft Marketplace trust, and publishing to a marketplace is a separate step.

Signatures are not timestamped. Rebuild and sign again when the certificate expires.

## Requirements

- Node 22.
- Java 21 to run Gradle, and a Java 25 compiler for the Rider platform.
- The .NET SDK and the .NET 10 runtime.

## Build, sign and check

Run these from the repository root. `VERSION` is the release version. Choose a subdirectory of `artifacts` without symbolic links or junctions. The output folder must be empty before a build.

```sh
dotnet run tools/PluginRelease.cs -- build artifacts/plugins VERSION
dotnet run tools/PluginRelease.cs -- inspect artifacts/plugins VERSION
dotnet run tools/PluginRelease.cs -- sign artifacts/plugins VERSION
dotnet run tools/PluginRelease.cs -- verify artifacts/plugins VERSION
```

| Command | Environment variables needed |
| --- | --- |
| `build`, `inspect` | None |
| `sign` | `CERTUM_USER_ID`, `CERTUM_OTP_URI`, `CERTUM_CERT_FINGERPRINT` |
| `verify` | `CERTUM_CERT_FINGERPRINT` |

To test the format and tamper checks without a key, run `npm ci` in `Plugins/RPF.VSCode`, then:

```sh
dotnet run tools/PluginRelease.cs -- self-test artifacts/plugin-signing-fixture VERSION
```

## Find Java and Rider

| Variable | Purpose |
| --- | --- |
| `RPF_GRADLE_JAVA_HOME` | The Java 21 folder. |
| `RPF_BUILD_JAVA_HOME` | The Java 25 folder. |
| `RPF_RIDER_HOME` | An installed Rider to build against. |

Set `RPF_REQUIRE_VSCODE_MARKETPLACE_SIGNATURE=1` to also run Microsoft's signature check during `verify`. It can reject a certificate that is only an author certificate.

## Format references

- [VSCE signing](https://github.com/microsoft/vscode-vsce/blob/main/src/package.ts)
- [VS Code extension security](https://code.visualstudio.com/docs/configure/extensions/extension-runtime-security)
- [JetBrains plugin signing](https://plugins.jetbrains.com/docs/intellij/plugin-signing.html)
- [ZIP Signer](https://github.com/JetBrains/marketplace-zip-signer)
- [SafeSign](https://github.com/glennawatson/SafeSign)

Release commands use the fixed `artifacts/plugins` workspace. The self-test uses
`artifacts/plugin-signing-fixture`. The directory argument must match that location;
custom paths and absolute paths are rejected.
