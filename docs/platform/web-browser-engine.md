# Web browser engine

[Docs](../README.md) > [Platforms](README.md) > Web browser engine

**In one line:** ship the Servo web engine with a portable app so `WebBrowser` can show pages.

A web control needs a web engine, which is the software that loads and draws pages. A portable app does not include one, so you supply it. This page covers that step, and [WebBrowser](../controls/web-browser.md) covers using the control.

You can skip this page for `WindowsWpf`, where `WebBrowser` uses the Internet Explorer engine. `WebBrowser` is an older WPF control. Apps only for Windows often use Microsoft's WebView2 instead, but it does not work on Linux or macOS.

## What you need

**Servo** is an open source web engine. The package `RPF.Browser.Servo` connects `WebBrowser` to it. The SDK adds this package to portable apps by default.

> [!IMPORTANT]
> **Limit: you must supply the engine.** The package does not contain Servo. You need a Servo build with the extra functions RPF calls, so a standard Servo release does not work.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Control(["WebBrowser control"]):::view
    Provider(["RPF.Browser.Servo package"]):::model
    Engine(["Servo engine file, which you ship"]):::warn
    Control -->|"navigate and input"| Provider
    Provider -->|"calls"| Engine
    Engine -->|"page picture"| Provider
    Provider -->|"draws"| Control
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef warn fill:#FDE7E4,stroke:#C98A82,color:#410E0B
```

| System | Engine file |
| --- | --- |
| Linux | `libservo_capi.so` |
| Windows | `servo_capi.dll` |
| macOS | `libservo_capi.dylib` |

If your app has no web view, leave the package out:

```xml
<PropertyGroup>
  <RPFEnableWebBrowser>false</RPFEnableWebBrowser>
</PropertyGroup>
```

## Try an engine on your computer

Set the `RPF_SERVO_ENGINE_PATH` environment variable to the full path of the engine file.

```sh
RPF_SERVO_ENGINE_PATH=/opt/servo/libservo_capi.so dotnet run
```

An environment variable is a named value that your shell passes to programs.

## Ship the engine with your app

The SDK can copy the engine into your build and publish output.

1. Make a folder for the engine. Inside it, make one folder for each [runtime identifier (RID)](../getting-started/build-and-publish.md), such as `linux-x64`.
2. Make a second folder for the license and notice files of the engine and its libraries.
3. Add these properties to your project.

   ```xml
   <PropertyGroup>
     <RuntimeIdentifier>linux-x64</RuntimeIdentifier>
     <RPFOptionalNativeAssetsRoot>$(MSBuildProjectDirectory)/engines</RPFOptionalNativeAssetsRoot>
     <RPFOptionalNativeNoticesRoot>$(MSBuildProjectDirectory)/engine-licenses</RPFOptionalNativeNoticesRoot>
     <RPFStageServoEngine>true</RPFStageServoEngine>
   </PropertyGroup>
   ```

4. Publish.

   ```sh
   dotnet publish -c Release -r linux-x64
   ```

With these folders, the engine goes at `engines/linux-x64/libservo_capi.so`. The SDK copies it beside your app. It copies your notices to `licenses/optional-native/`.

## Ship the libraries the engine needs

Servo needs other libraries. List them so the SDK copies them too.

```xml
<ItemGroup>
  <RPFOptionalNativeDependency Include="$(MSBuildProjectDirectory)/engine-libraries/libExample.so" />
  <RPFOptionalNativeTreeFile Include="$(MSBuildProjectDirectory)/engine-plugins/libplugin.so">
    <DestinationPath>lib/plugins/libplugin.so</DestinationPath>
  </RPFOptionalNativeTreeFile>
</ItemGroup>
```

| Item | Where the file goes |
| --- | --- |
| `RPFOptionalNativeDependency` | Beside your app. |
| `RPFOptionalNativeTreeFile` | The relative path in `DestinationPath`. Use it for plugins in subfolders. |

`DestinationPath` uses forward slashes. It cannot use `..`. Each part can use only English letters, digits, `_`, `-` and single dots inside the name.

> [!WARNING]
> **Watch out: some file names fail.** Spaces, `+` and a leading dot cause `RPF0107`, so `libstdc++.so` cannot be a tree file. Paths that differ only in letter case count as the same file (`RPF0108`).

## Fix staging errors

| Error | What to do |
| --- | --- |
| `RPF0100` | Set `RuntimeIdentifier` to `win`, `linux` or `osx`, followed by `-x64` or `-arm64`. |
| `RPF0101` | Set `RPFOptionalNativeNoticesRoot` to a folder that holds files. |
| `RPF0102` | Put the engine file in the RID folder. |
| `RPF0103`, `RPF0106` | A listed library or plugin file does not exist. |
| `RPF0104` | `RPFStageServoEngine` needs `RPFEnableWebBrowser` and `RPFOptionalNativeAssetsRoot`. |
| `RPF0105` | Tree files need `RPFOptionalNativeAssetsRoot`. |
| `RPF0107`, `RPF0108` | Fix a `DestinationPath` that is invalid or used twice. |

## Where RPF looks for the engine

RPF uses the first of these that applies:

1. The path you pass to `ServoBrowserBackendFactory`.
2. The `RPF_SERVO_ENGINE_PATH` environment variable. The file must exist.
3. `runtimes/<rid>/native/` under your app folder.
4. Your app folder.

> [!WARNING]
> **Watch out: a missing engine fails at run time.** Creating the browser view throws `InvalidOperationException`. The message names the file to deploy.

To choose the path in code, set the factory before you create a `WebBrowser`:

```csharp
#if RPF_PORTABLE
RPF.Presentation.PresentationRuntime.BrowserBackendFactory =
    new RPF.Browser.Servo.ServoBrowserBackendFactory(Path.Combine(AppContext.BaseDirectory, "engine", "libservo_capi.so"));
#endif
```

## See the engine's log messages

Set the `RPF_SERVO_DIAGNOSTICS` environment variable to `1` to turn on the engine's logging. Use it when a page does not load or draw. RPF turns logging on once, when the first browser view starts.

```sh
RPF_SERVO_DIAGNOSTICS=1 dotnet run
```

`RPF_SERVO_ENGINE_PATH` and `RPF_SERVO_DIAGNOSTICS` are listed with the other [environment variables](../getting-started/project-options.md#environment-variables).

## What the portable WebBrowser supports

| Supported | Not supported |
| --- | --- |
| `Source`, `Navigate`, `NavigateToString`, `NavigateToStream`, history and `Refresh`. | `Document`, which throws `NotSupportedException`. |
| `Navigating`, `Navigated` and `LoadCompleted`. | Setting `ObjectForScripting`, which throws `NotSupportedException`. |
| Keyboard and mouse input. | Script arguments that are objects. |
| `InvokeScript` with `null`, text, `bool` and number arguments. | [COM and ActiveX](interop.md). |
| Script dialogs and new windows that your code handles. | Built-in file picker, permission prompt and sign-in box. |

## Limits

- The portable web browser is partial. Test each page your app depends on.
- Web support is that of the engine build you ship.
- Staging copies files. It does not check that the engine or its libraries work on the target computer.
- Servo and its libraries have their own licenses. Check them before you give your app to others.

## Go deeper

### How it works

`WebBrowser` asks `PresentationRuntime.BrowserBackendFactory` for an `IBrowserBackend`. `ServoBrowserBackendFactory.CreateBackend` resolves the engine path, loads that file and starts a session. The engine draws pages, and RPF draws the picture inside the control.

### Exceptions and edge cases

| Condition | Result |
| --- | --- |
| A blank path passed to the factory | `ArgumentException`. |
| A relative path passed to the factory | `ArgumentException`. |
| `RPF_SERVO_ENGINE_PATH` names no existing absolute file | `InvalidOperationException`. |
| No engine found | `InvalidOperationException`. |
| Engine shutdown from a thread that did not create it | `InvalidOperationException`. |

### Threading

The engine belongs to the thread that created it. Use the control from the UI thread only.

### Extend or replace it

Implement `IBrowserBackendFactory`, which has one method, `CreateBackend`, and set it on `PresentationRuntime.BrowserBackendFactory`. `WebBrowser` then uses your web engine instead of Servo.

### Differences from WPF

WPF hosts the Internet Explorer engine through ActiveX. Portable RPF hosts Servo, so pages can look and behave differently. The table above lists the members that are not supported.

### Source

- `src/RPF.Browser.Servo/ServoBrowserBackendFactory.cs`
- `src/RPF.Browser.Servo/ServoBrowserBackend.cs`
- `src/RPF.PresentationFramework/WebBrowser.cs`
- `src/RPF.PresentationFramework/IBrowserBackendFactory.cs`

## See also

- [WebBrowser](../controls/web-browser.md)
- [Native dependencies](native-dependencies.md)
