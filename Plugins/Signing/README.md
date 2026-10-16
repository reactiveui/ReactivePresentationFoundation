# IDE release signatures

`BuildDeploy` builds both plugins from the planned release SHA and version, publishes one framework-dependent .NET 10 designer host, checks its desktop Skia/HarfBuzz payloads, and packages that same host in both IDE distributions. The release validates embedded icons against `assets/branding` by SHA256. The signed artifact contains both IDE packages, the VSIX `.manifest` and `.p7s` sidecars, and the public `author.crt` certificate. Keep the sidecars with the VSIX.

The shared host retains Windows/Linux x64 and ARM64, Linux musl x64 and macOS native assets. Debug symbols and other native architecture folders are removed before packaging; archive validation rejects them if reintroduced. Each plugin includes its own README and the repository LICENSE, checked against the canonical source bytes.

Rider receives a native JetBrains Marketplace ZIP Signer signature covering the outer plugin ZIP. The signing bridge uses the official ZIP Signer library with SunPKCS11 to access the existing non-exportable Certum key. The upstream CLI's keystore loader opens an input file, which cannot load a PKCS11 token; the bridge explicitly loads the token with a null stream. Verification checks the ZIP signing block, archive contents, and configured author SHA256 fingerprint.

VS Code receives **Certum author provenance**, a detached CMS signature over the official VSCE content manifest. Verification checks the CMS signature, expected author certificate and validity, then regenerates the manifest from the packaged VSIX and requires byte equality. This is an author signature in VSCE's supported detached format; it does **not** grant Microsoft's Marketplace trust or imply that installing a local VSIX invokes Microsoft's verifier. Microsoft signs extensions through its Marketplace service. Marketplace publishing is outside this workflow.

Set `RPF_REQUIRE_VSCODE_MARKETPLACE_SIGNATURE=1` when running `verify` to additionally invoke Microsoft's `vsce verify-signature` trust-policy verifier. An ordinary Certum author certificate may be rejected as untrusted; this option fails rather than weakening that policy. Obtaining the service signature requires publishing through the Marketplace, which is not authorized by this release workflow. No additional private key is required for the author signatures: CI uses the existing `CERTUM_USER_ID`, `CERTUM_OTP_URI`, and `CERTUM_CERT_FINGERPRINT` secrets through `setup-ssign`.

Signatures currently validate certificate lifetime at verification time; these plugin format signatures are not RFC3161 timestamped. They must be renewed/rebuilt when the author certificate expires. No production signature can be tested without the configured Certum key and its complete certificate chain.

From the repository root, with Node 22, Java 21 for Gradle/signing, a Java 25 compiler toolchain for the configured Rider platform, and the pinned .NET SDK:

```sh
dotnet run tools/PluginRelease.cs -- build artifacts/plugins 0.1.1
# Recheck unsigned archives without rebuilding or requiring a private key:
dotnet run tools/PluginRelease.cs -- inspect artifacts/plugins 0.1.1
# On the Linux release runner after setup-ssign, with its existing Certum environment:
dotnet run tools/PluginRelease.cs -- sign artifacts/plugins 0.1.1
# No private-key credentials needed; retain CERTUM_CERT_FINGERPRINT:
dotnet run tools/PluginRelease.cs -- verify artifacts/plugins 0.1.1
# Credential-free format and tamper check (requires npm ci in Plugins/RPF.VSCode):
dotnet run tools/PluginRelease.cs -- self-test artifacts/plugin-signing-fixture 0.1.0
```

The build destination must be empty, and signed output appears only after both package formats pass verification. The pinned ZIP Signer 0.1.43 all-in-one JAR is checked against a committed SHA256 before execution. Java is only a build-time signing bridge; neither plugin requires this Java bridge at runtime.

Set `RPF_SIGNING_JAVA_HOME` to the Java 21 installation when another JDK is on PATH. The plugin build and signing bridge otherwise try `JAVA_HOME_21_X64`, then `java` on PATH. Release CI installs Java 21 explicitly. ZIP Signer 0.1.43's bundled protobuf uses APIs deprecated by Java 24, so the bridge uses its supported Java 21 runtime without disabling warnings. Set `RPF_RIDER_HOME` to an existing Rider installation for local builds; CI resolves the Rider platform through its supported Maven distribution.

The build discovers Java 25 from `RPF_BUILD_JAVA_HOME`, `JAVA_HOME_25_X64`, `JAVA_HOME`, or an installed Rider's `jbr` directory. CI installs Java 25 through `setup-ssign`. Both compiler homes are passed explicitly to Gradle, so a portable JDK does not require a system-wide installation.

Authoritative format references:

- [VSCE signing contract and manifest commands](https://github.com/microsoft/vscode-vsce/blob/main/src/package.ts)
- [Microsoft extension runtime security](https://code.visualstudio.com/docs/configure/extensions/extension-runtime-security)
- [JetBrains plugin signing](https://plugins.jetbrains.com/docs/intellij/plugin-signing.html)
- [ZIP Signer library](https://github.com/JetBrains/marketplace-zip-signer)
- [ZIP Signer keystore loader](https://github.com/JetBrains/marketplace-zip-signer/blob/master/lib/src/main/kotlin/org/jetbrains/zip/signer/signer/SignerInfoLoader.kt)
