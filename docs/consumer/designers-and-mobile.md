# Editors, designers and experimental mobile targets

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Visual Studio on Windows

Use a Windows TFM with `UseWPF=true` and resolve the actual `ReactiveUI.RPF.Sdk` package before opening the project. Windows design-time builds deliberately select Microsoft WPF, including when `RPFBackend=Portable` was requested. This retains the native WPF design-time route; its preview does not establish portable rendering behavior.

Visual Studio 2026 was checked with window and reusable UserControl fixtures. Open [RPF.Samples.slnx](../../samples/RPF.Samples.slnx) after [building packages](getting-started.md). Use a real Portable build/run to assess the portable implementation.

## VS Code portable designer

Install the RPF designer VSIX through VS Code's **Extensions: Install from VSIX** action. Open a XAML file and run **RPF: Open XAML Preview to the Side**. The [VS Code plugin guide](../../Plugins/RPF.VSCode/README.md) documents VS Code 1.90+, the required .NET 10 runtime on PATH (or configured host/runtime paths), settings and source build commands.

The preview re-renders on edits or saves and retains the last good image when markup is invalid. It includes a toolbox, outline, property inspector, click/caret selection and document edits for move/resize/delete. Ordinary WPF projects preview through the portable RPF renderer; this is not Microsoft's WPF designer.

## Rider portable designer

Install the plugin ZIP using **Settings | Plugins | Install from Disk**. The [Rider/designer guide](../../Plugins/README.md) documents Rider 2025.2+, its .NET runtime requirement, split editor, design surface, toolbox, outline/property grid and source build/test commands. Release builds use JDK 21 for Gradle/signing and a Java 25 compiler toolchain for the configured Rider platform; see the [build prerequisites](../../Plugins/Signing/README.md).

Both plugins reuse `RPF.Designer.Host`: it compiles supported XAML with the real compiler and project C# sources, loads a collectible preview assembly, runs initialization/layout and returns a Skia PNG with element locations. They provide live **design preview**; that capability does not establish hot reload inside a running application.

## Preview and platform boundaries

The preview covers supported portable controls/properties. Controls requiring native engine libraries that are not shipped with the designer are excluded. Event/design-time attributes are removed for preview. External-assembly custom controls, resource/property-element editing, full template/trigger/animation state and remote-project source availability have limits described by the plugin guides.

Windows, Linux and macOS x64/Arm64 are plugin targets. Actual platform validation must be read from the recorded receipts; target declarations and packaged Skia libraries do not prove every platform/architecture works. macOS/untested ARM execution remains unverified here. Fonts and portable glyphs can differ from native WPF.

Build application projects once to generate XAML members for subsequent code completion. For multi-TFM applications choose the original TFM with `-f` and the intended backend; avoid concurrent builds that normalize to the same effective TFM/output. See [targeting](platforms-and-targeting.md) and [XAML item semantics](../sdk-xaml-inputs.md).

## Signed plugin artifacts

The release workflow is configured to collect verified plugin output in `signed-plugins`, with optional GitHub release attachments. Rider uses a natively signed plugin ZIP. VS Code output includes its VSIX plus a hash/provenance manifest and detached `.p7s` author signature using the configured Certum signer.

Certum author provenance is independent from VS Code Marketplace verification: Marketplace trust is service-issued and is not conferred by an ordinary Certum certificate. A detached author signature does not turn an install-from-file VSIX into a Marketplace-verified extension. Use [release instructions](../releasing.md) and the included verification metadata; do not assume a locally built archive has been signed. Marketplace publication is not enabled by default.

## Android and iOS

Mobile is experimental roadmap work following desktop compatibility. The current SDK/native asset workflow documents only `win`, `linux` and `osx` desktop RIDs on x64/Arm64. It does not supply an Android/iOS application host, mobile native payload set, verified mobile designer or supported store deployment procedure.

Do not infer mobile support from the cross-platform goal or from managed .NET assets. Follow the [desktop roadmap](../desktop-compatibility-backlog.md) for priorities; application-specific mobile feasibility requires separate implementation and validation.
