# Browser, media and 3D providers

[Canonical README](../../README.md) · [Guide index](README.md)

## Provider selection and deployment

Portable executable projects using `UseWPF=true` automatically reference and lazily register browser, media and viewport adapters. The default registration preserves a provider supplied by application code and retires instances it owns. Libraries do not need to host native engines.

| Feature | SDK opt-out | Adapter and external requirements |
| --- | --- | --- |
| WebBrowser | `RPFEnableWebBrowser=false` | `RPF.Browser.Servo`; separately deployed Servo engine and dependencies |
| MediaElement/MediaPlayer | `RPFEnableMedia=false` | `RPF.Media.Rust`; actual reviewed native media engine and its FFmpeg/platform dependencies |
| Viewport3D | `RPFEnableViewport3D=false` | `RPF.Viewport.Rust`; actual reviewed viewport engine and working Vulkan/platform driver |

Managed adapter packages and a six-RID window package do not supply or validate every external engine. Current real browser/media/viewport engine evidence is Linux-specific; macOS and untested ARM engines remain unverified. Native Windows WPF builds retain Microsoft's native implementations.

## Browser

Deploy the external engine and its dependencies separately. Set `RPF_SERVO_ENGINE_PATH` to its absolute shared-library path. The current verified engine is Linux x64; building the adapter for a RID does not establish engine execution on that RID. The Native AOT C# adapter migration has separate validation requirements; see [the migration report](../rust-native-aot-migration.md).

The [browser compatibility assessment](../browser-compatibility.md), [provider package](../../src/RPF.Browser.Servo/README.md) and [backend guide](../browser-backend.md) cover navigation/history, tabs and visible views, `InvokeScript`, pointer/keyboard input, controls over browser content, software WebGL/WebAudio and native popup adoption. Portable alert/confirm/prompt callbacks permit owner-thread responses; no default graphical dialog is supplied. Portable `Document`, non-null `ObjectForScripting`, complete dialog and security/failure behavior remain incomplete. Native WPF retains its COM/ActiveX browser behavior.

## Media and clocks

Start with [media controls](../media-controls.md), [lifecycle](../media-lifecycle.md), [logical MediaClock binding](../media-clock-binding.md) and [SDK integration](../desktop-media-viewport-sdk.md). These guides cover source URI/copy metadata, independent transport, retained frames, asynchronous failures, provider ownership and logical clock transport. Logical clock time and acknowledged provider position do not establish physical device/audio-slip synchronization.

The [native media guide](../native-media.md) documents real FFmpeg local-file decoding and dependencies, bounded frame budgets, teardown and the Linux correctness receipts. Device audio, complete codec/container coverage, hardware/platform behavior and full WPF parity require separate validation. Observe source failures and release owned sessions/resources through the documented lifecycle.

## Media3D and Viewport3D

[Media3D mathematics](../media3d-mathematics.md) describes double-precision values, row-vector conventions, transforms, quaternions and matrix inversion. [Scenes](../media3d-scenes.md) covers Freezable scene resources, cameras, meshes, models, materials/lights and collection ownership. [Viewport controls](../viewport-controls.md) adds actual visual children, CPU picking, scoped XAML and optional provider-backed rendering.

The [native viewport guide](../native-viewport.md) records offscreen Vulkan depth/lighting/opaque-texture correctness, resource lifetimes and software-Vulkan evidence. Full brushes/transparency/material groups, routed 3D input, automation, hardware behavior and all-platform WPF pixel parity remain incomplete.

## Explicit optional media/viewport engine payloads

The [SDK native asset target](../../src/RPF.Sdk/Sdk/DesktopNativeAssets.targets) accepts reviewed external bytes:

```xml
<PropertyGroup>
  <RuntimeIdentifier>linux-x64</RuntimeIdentifier>
  <RPFOptionalNativeAssetsRoot>/reviewed/engines</RPFOptionalNativeAssetsRoot>
  <RPFOptionalNativeNoticesRoot>/reviewed/notices</RPFOptionalNativeNoticesRoot>
</PropertyGroup>
<ItemGroup>
  <RPFOptionalNativeDependency Include="/reviewed/dependencies/libExample.so" />
</ItemGroup>
```

These absolute paths and the dependency filename are examples; supply real platform-specific inputs. The root has direct RID subdirectories: for this RID, enabled providers require `/reviewed/engines/linux-x64/librpf_media.so` and `librpf_viewport_native.so`. Windows uses `rpf_media.dll`/`rpf_viewport_native.dll`; macOS uses `librpf_media.dylib`/`librpf_viewport_native.dylib`. Disable unused providers rather than supplying placeholders.

The SDK copies enabled engine files/dependencies to build/publish output and copies configuration-specific notices/provenance under `licenses/optional-native`. It requires an explicit supported desktop RID, a nonempty notices tree and existing input files (`RPF0100`–`RPF0103`). These checks do not verify arbitrary supplied engine ABI/platform behavior. Deploy and validate all actual transitive dependencies on the target machine.

Servo and FFmpeg/platform dependencies have their own licenses. Consult [licensing](../licensing.md), [native media](../native-media.md), [native viewport](../native-viewport.md) and the configuration-specific notices before redistributing. The signed window/geometry package workflow is separate from external engine payload review.
