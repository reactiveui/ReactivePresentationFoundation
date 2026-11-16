# Current RPF state

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../README.md) · [Consumer guide](consumer/README.md) · [Documentation index](README.md)

The validation records below describe dated source snapshots. The SDK, platform and work-tracking pointers were reviewed against the repository on **3 November 2026**. This page separates the active development model from the dated evidence retained throughout the repository.

## Source of truth

| Question | Authoritative source |
| --- | --- |
| Build SDK and test runner | Latest .NET 11 SDK; [global.json](../global.json) selects Microsoft.Testing.Platform only |
| Runtime target frameworks | [Directory.Build.props](../Directory.Build.props): net10.0/net11.0, with Windows and workload-dependent Apple variants |
| Native WPF versus portable selection | [SDK targets](../src/RPF.Sdk/Sdk/Sdk.targets): backend defaults, package references and portable target conversion |
| Compiler host | [SDK targets](../src/RPF.Sdk/Sdk/Sdk.targets): packaged net10.0 XAML compiler |
| Build/package/verification commands | [Build.cs](../tools/Build.cs) and [build guide](consumer/repository-and-releases.md) |
| Remaining implementation work | [Missing API inventory](missing-api-by-assembly.md), [desktop backlog](desktop-compatibility-backlog.md) and scoped guides |

The portable implementation uses managed window/input, media and viewport paths. The browser's current bridge calls the external Servo engine directly from managed code. Older Rust adapter instructions describe retained tooling or historical routes; they are not prerequisites for ordinary managed portable execution. External native libraries and platform services remain necessary for the features that use them. See [migration details](rust-native-aot-migration.md).

## Supported scenarios and limits

Use the [consumer guide](consumer/README.md) for application-facing instructions and [compiled bindings](compiled-bindings.md) for the optional typed binding extension. Inline formatting, embedded UI, backgrounds, decorations and text effects have scoped implementation evidence; the text/document system remains partial. Dependency-property, binding and animation compatibility work continues in the inventory.

Neither a matching declaration nor an isolated fixture proves a complete control or feature family. The [API baseline](api-parity-baseline.md) and [control ledger](control-compatibility.md) retain their own inventory dates and scopes. Avoid treating their counts as current behavioral coverage. General WPF parity, full presentation Native AOT, complete accessibility/IME/printing and all desktop hardware/platform combinations remain open.

## Recorded validation routes

These are retained results from their recorded source compositions, not tests executed by this documentation refresh. Later scoped receipts may cover newer changes; they do not replace a full-suite result automatically.

| Record | Date and scope |
| --- | --- |
| [Windows](../validation/current/windows.md) | 24 October: canonical verification recorded 15,993 passed, 0 failed and 30 prerequisite skips; packaged .NET 10/11 portable and native WPF application routes passed. |
| [Fedora Linux](../validation/current/linux.md) | 24 October: canonical verification recorded 15,985 passed, 0 failed and 22 expected skips; separate real Servo, media, viewport, clipboard and bounded Native AOT probes are listed without double-counting. |
| [Fedora WSL2 environment](../validation/current/wsl2.md) | Reproducible environment setup and native prerequisite checks; see [setup guide](fedora-wsl2-setup.md). |
| [Validation catalog](../validation/README.md) | Reusable entry points and checksum-verified restoration of archived historical logs. |

The Fedora record uses software-rendered WSL/KDE sessions and an external Servo engine. It does not certify physical GPU hardware, all six RIDs or macOS execution. The Core and browser Native AOT executables establish only those bounded scenarios. Current correctness requires freshly built scoped tests and the relevant platform probes.

## Documentation navigation

The [documentation index](README.md) preserves the detailed contract and evidence links formerly accumulated in the root README. Dated dossiers remain historical records; their old framework matrices, acceptance states and limitations must be read in that context. New users should begin with [getting started](consumer/getting-started.md), then [build and publish](consumer/build-and-publish.md).
