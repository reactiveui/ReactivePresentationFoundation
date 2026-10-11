# Verification receipt — 2026-11-11

| Check | Windows x64 | Fedora 45 x64 |
|---|---|---|
| Managed source-project framework fixture | 3/3 pass | 3/3 pass |
| Managed build warnings/errors | 0/0 | 0/0 |
| Bounded native registry fixture | 2/2 pass | 2/2 pass |
| Bounded strict native publication | Succeeded | Succeeded |
| Full-framework strict AOT publication | Failed in existing XAML roots | Failed in existing XAML roots |

Windows SDK: 11.0.100. Fedora SDK: 11.0.100-rc.3.26522.148. Target framework:
net10.0. macOS: not verified.

Managed framework build: `dotnet build validation/ShaderEffectAot/ShaderEffectAot.csproj
-c Release -r <platform>-x64 -m:1 -p:PublishAot=false
-p:MinVerVersionOverride=0.1.0`, followed by the generated executable with
`--progress off`. Windows used a separate artifacts directory. Fedora used a
source copy containing the root analyzer configuration, build tools and schemas.

Bounded native build: `dotnet publish
validation/ShaderEffectAot/RegistryNative/RegistryNative.csproj -c Release
-r <platform>-x64 -m:1 -p:MinVerVersionOverride=0.1.0
--artifacts-path <isolated-directory> -o <publish-directory>`, followed by
`RegistryNative --progress off` (`RegistryNative.exe` on Windows).
`DOTNET_PROCESSOR_COUNT=1` limited build concurrency.

The source-controlled native executable project sets `PublishDocumentationFile=false`
while retaining generated documentation and all diagnostics. This avoids the
Fedora SDK's final publish-copy request for a nonexistent managed-output XML file.

The native fixture source-links the unchanged production registry into an ordinary
library and uses a minimal shader base-type stand-in. It checks registration and
constructor metadata only. The managed fixture checks actual Freezable clone
integration. No full-framework Native AOT claim follows from these results.

Full-framework strict publication retained `IL2026`, `IL3050`, and `IL2111`
errors from generated System.Xaml registrations of `System.Type`, and `IL3050`
from `ArrayExtension.ProvideValue`. No diagnostic suppressions were added.
