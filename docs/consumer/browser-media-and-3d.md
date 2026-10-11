# Browser, media and 3D providers

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Provider selection and deployment

Portable executable projects using `UseWPF=true` automatically reference and lazily register browser, media and viewport adapters. The default registration preserves a provider supplied by application code and retires instances it owns. Libraries do not need to host native engines.

| Feature | SDK opt-out | Adapter and external requirements |
| --- | --- | --- |
| WebBrowser | `RPFEnableWebBrowser=false` | `RPF.Browser.Servo`; separately deployed Servo engine and dependencies |
| MediaElement/MediaPlayer | `RPFEnableMedia=false` | `RPF.Media` (managed); FFmpeg 6.1 to 9.x shared libraries installed on the machine, plus PulseAudio/PipeWire, `winmm` or AudioToolbox for sound |
| Viewport3D | `RPFEnableViewport3D=false` | `RPF.Viewport` (managed software rasterizer); nothing else to install |

Only the browser needs a separately deployed native engine. Media decoding depends on FFmpeg being installed. Current evidence is Linux-specific: the Windows and macOS audio sinks have not been run. Native Windows WPF builds retain Microsoft's native implementations.

## Browser

Deploy the external engine and its dependencies separately. Set `RPF_SERVO_ENGINE_PATH` to its absolute shared-library path. The provider composes a managed C# bridge directly with the external engine; a separate `rpf_servo` adapter shared library is not required. The recorded genuine-engine execution is Linux x64; compiling the managed provider for another RID does not establish engine execution on that RID. Dispose sessions and call `ServoBrowserSession.ShutdownCurrentThreadRuntime()` on their owner thread before it exits. Historical adapter migration evidence is recorded in [the migration report](../rust-native-aot-migration.md).

The [browser compatibility assessment](../browser-compatibility.md), [provider package](../../src/RPF.Browser.Servo/README.md) and [backend guide](../browser-backend.md) cover navigation/history, tabs and visible views, `InvokeScript`, pointer/keyboard input, controls over browser content, software WebGL/WebAudio and native popup adoption. Portable alert/confirm/prompt callbacks permit owner-thread responses; no default graphical dialog is supplied. Portable `Document`, non-null `ObjectForScripting`, complete dialog and security/failure behavior remain incomplete. Native WPF retains its COM/ActiveX browser behavior.

## Media and clocks

Start with [media controls](../media-controls.md), [lifecycle](../media-lifecycle.md), [logical MediaClock binding](../media-clock-binding.md) and [SDK integration](../desktop-media-viewport-sdk.md). These guides cover source URI/copy metadata, independent transport, retained frames, asynchronous failures, provider ownership and logical clock transport. Logical clock time and acknowledged provider position do not establish physical device/audio-slip synchronization.

The [media guide](../native-media.md) documents local-file decoding through FFmpeg, its dependencies, bounded frame budgets and teardown. Device audio, complete codec/container coverage, hardware/platform behavior and full WPF parity require separate validation. Observe source failures and release owned sessions/resources through the documented lifecycle.

## Media3D and Viewport3D

[Media3D mathematics](../media3d-mathematics.md) describes double-precision values, row-vector conventions, transforms, quaternions and matrix inversion. [Scenes](../media3d-scenes.md) covers Freezable scene resources, cameras, meshes, models, materials/lights and collection ownership. [Viewport controls](../viewport-controls.md) adds actual visual children, CPU picking, scoped XAML and optional provider-backed rendering.

The [Viewport3D guide](../native-viewport.md) describes the managed software rasterizer: depth, lighting, opaque textures and resource lifetimes. Full brushes/transparency/material groups, routed 3D input, automation and all-platform WPF pixel parity remain incomplete.

## Explicit optional native engine payloads

The [SDK native asset target](../../src/RPF.Sdk/Sdk/DesktopNativeAssets.targets) accepts reviewed external bytes, for example for the Servo browser engine:

```xml
<PropertyGroup>
  <RuntimeIdentifier>linux-x64</RuntimeIdentifier>
  <RPFOptionalNativeAssetsRoot>/reviewed/engines</RPFOptionalNativeAssetsRoot>
  <RPFStageServoEngine>true</RPFStageServoEngine>
  <RPFOptionalNativeNoticesRoot>/reviewed/notices</RPFOptionalNativeNoticesRoot>
</PropertyGroup>
<ItemGroup>
  <RPFOptionalNativeDependency Include="/reviewed/dependencies/libExample.so" />
</ItemGroup>
```

These paths are examples. Supply the reviewed engine in the root's subdirectory for the selected RID, using the filename `servo_capi.dll` on Windows, `libservo_capi.so` on Linux, or `libservo_capi.dylib` on macOS. With `RPFStageServoEngine` enabled, builds require that file and the associated notices. List additional shared libraries through `RPFOptionalNativeDependency`. The SDK copies the engine and dependencies beside the application and copies notices under `licenses/optional-native` in both build and publish output. Media and Viewport3D need no entries here.

The SDK copies enabled engine files/dependencies to build/publish output and copies configuration-specific notices/provenance under `licenses/optional-native`. It requires an explicit supported desktop RID, a nonempty notices tree and existing input files (`RPF0100`–`RPF0103`). These checks do not verify arbitrary supplied engine ABI/platform behavior. Deploy and validate all actual transitive dependencies on the target machine.

Servo and FFmpeg have their own licenses. Consult [licensing](../licensing.md), [media](../native-media.md) and the configuration-specific notices before redistributing.
