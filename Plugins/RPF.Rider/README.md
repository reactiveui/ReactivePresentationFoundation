# RPF XAML Designer for Rider

The Reactive Presentation Foundation designer adds a portable XAML preview, outline, toolbox and property inspector to Rider. It uses the same .NET host, XAML compiler and Skia renderer as the RPF VS Code extension.

## Install and use

Obtain the signed Rider ZIP from the `signed-plugins` release artifact. In Rider, choose **Settings → Plugins → Install Plugin from Disk**, select the ZIP, and restart if prompted. Open a XAML file and select its designer view. Edits to layout and properties update the source document and support ordinary undo/redo.

Install the **.NET 10 runtime** and make `dotnet` available to Rider, or configure its path in the RPF designer settings. The framework-dependent host includes desktop Skia and HarfBuzz assets. Windows, Linux and macOS are intended targets; use the [validation record](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/desktop-validation.md) for executed platform checks.

The preview renders the supported portable RPF feature set. It is not Microsoft's Visual Studio WPF designer, and it does not establish complete WPF control or third-party library compatibility. Invalid XAML preserves the last successful frame and reports a diagnostic.

## Build and verify

From the repository root, use `dotnet run tools/PluginRelease.cs -- build artifacts/plugins ACTUAL_RELEASE_VERSION` to package both IDE plugins with the same designer host. This requires the repository's .NET SDK, Node and JDK prerequisites. For standalone development, see the [plugin guide](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/Plugins/README.md).

Release CI signs the outer ZIP using JetBrains ZIP Signer and the configured Certum certificate. Keep the published author certificate and verify the expected fingerprint using the [signing guide](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/Plugins/Signing/README.md). Marketplace publication remains a separate operation.

The distribution includes this README and the repository LICENSE, including applicable bundled dependency notices. Start with the [RPF consumer documentation](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md) for SDK migration, feature status and deployment.
