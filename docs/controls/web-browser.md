# WebBrowser

[Docs](../README.md) > [Controls](README.md) > WebBrowser

**In one line:** A `WebBrowser` shows web pages inside your window.

## Show a page

```xml
<WebBrowser x:Name="Browser" Source="https://example.com" />
```

## Choose a browser control

This is an old WPF control. With Windows WPF it uses the Internet Explorer engine, which many modern websites no longer support. RPF supports `WebBrowser` because WPF has it. On the Portable backend, it uses a different, modern engine.

> [!TIP]
> New Windows WPF apps use Microsoft's **`WebView2` control** instead, which runs on the Microsoft Edge engine. It comes in the `Microsoft.Web.WebView2` package and is for Windows only.

```xml
<!-- Windows WPF only, with the Microsoft.Web.WebView2 package -->
<wv2:WebView2 xmlns:wv2="clr-namespace:Microsoft.Web.WebView2.Wpf;assembly=Microsoft.Web.WebView2.Wpf"
              Source="https://example.com" />
```

## Know which engine draws the page

The page engine is the software that draws the web page. It depends on which [backend](../getting-started/backends-and-platforms.md) your app uses.

| Backend | Page engine |
| --- | --- |
| Windows WPF | The Windows browser component. |
| Portable | Servo, an open source web engine that you add yourself. |

> [!WARNING]
> **Watch out: no engine included.** The RPF packages do not include Servo. Without it, the control reports that the engine is missing. See [add the Servo engine](#add-the-servo-engine).

## Move around

```csharp
Browser.Navigate("https://example.org");

if (Browser.CanGoBack)
{
    Browser.GoBack();
}

Browser.Refresh();
```

## Show HTML you made yourself

```csharp
Browser.NavigateToString("<h1>Hello</h1><p>Made in C#.</p>");
```

## Stop a page from loading

The `Navigating` event lets you cancel. This example keeps the user on one site.

```xml
<WebBrowser Source="https://example.com" Navigating="OnNavigating" />
```

```csharp
using System.Windows.Navigation;

private void OnNavigating(object sender, NavigatingCancelEventArgs e) =>
    e.Cancel = e.Uri?.Host != "example.com";
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    start(["1. A navigation starts"]):::neutral
    navigating["2. Navigating is raised"]:::neutral
    cancel{"Did a handler set Cancel?"}:::neutral
    stopped(["The page does not load"]):::neutral
    navigated["3. Navigated: the new page arrives"]:::neutral
    loaded(["4. LoadCompleted: the page has finished"]):::neutral
    start --> navigating --> cancel
    cancel -->|"Yes"| stopped
    cancel -->|"No"| navigated
    navigated --> loaded
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Run a script

A script is JavaScript code that runs inside the web page.

```csharp
object? title = Browser.InvokeScript("eval", "document.title");
```

Arguments can be `null`, text, `bool` or numbers.

> [!NOTE]
> Call it **after `LoadCompleted`**. Do not trust anything that comes from a web page.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Source`, `Navigate(...)` | Choose the page. |
| `GoBack()`, `GoForward()`, `CanGoBack`, `CanGoForward` | Move through the history. |
| `Refresh()` | Load the page again. |
| `NavigateToString(...)`, `NavigateToStream(...)` | Show your own HTML. |
| `InvokeScript(...)` | Call script in the page. |
| `Navigating`, `Navigated`, `LoadCompleted` | Progress of each page. |
| `Dispose()` | Free the engine when you remove the control for good. |

## Observe navigation reactively

This example shows the current site name in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable pages = Browser.ObserveNavigated()
    .Subscribe(e => Title = e.Uri?.Host ?? "Browser");
Closed += (_, _) => pages.Dispose();
```

`ObserveNavigating()` and `ObserveLoadCompleted()` work the same way.

## Add the Servo engine

This section applies to the Portable backend. The SDK adds browser support to app projects by default. Set the [MSBuild property](../getting-started/project-options.md) `RPFEnableWebBrowser` to `false` to leave it out.

The engine file has a different name on each system:

| System | File |
| --- | --- |
| Linux | `libservo_capi.so` |
| Windows | `servo_capi.dll` |
| macOS | `libservo_capi.dylib` |

The file must be a Servo build that has the functions RPF calls. A plain Servo build does not have them. RPF looks for the file in this order:

1. The full file path in the `RPF_SERVO_ENGINE_PATH` environment variable.
2. `runtimes/<rid>/native/` under your app folder. `<rid>` is the [runtime identifier](../getting-started/build-and-publish.md), such as `linux-x64`.
3. Your app folder.

You must also ship the libraries the engine needs and its license notices.

## Answer dialogs and new windows

RPF adds methods in the `RPF.Presentation` namespace for the Portable backend.

> [!WARNING]
> **Watch out: page dialogs are answered for you.** By default, RPF closes `alert` boxes and answers "cancel" to `confirm` and `prompt`.

Give your own answer with a handler:

```csharp
using RPF.Presentation;

Browser.SetBrowserDialogHandler(static request => new BrowserDialogResponse(true, request.DefaultValue));
```

The handler runs on the UI thread. Treat the page's message as untrusted.

> [!WARNING]
> **Watch out: keep the handler simple.** It must not navigate, run script or pump messages. It must not close the browser, its window or the app.

Pages cannot open new windows unless you call `SetBrowserNewWindowPolicy(true)`. Then take each new browser with `TryTakeBrowserPopup` and place it in your own window.

## Go deeper

The type is [`WebBrowser`](../reference/system-windows-controls.md). This section describes the Portable backend with the Servo engine.

### How it works

The control creates its engine view on the first navigation, or at the first layout with a size. A factory in `PresentationRuntime.BrowserBackendFactory` makes it.

While any `WebBrowser` exists, the UI loop wakes about every millisecond to read engine events. The control draws the latest frame from the engine as an image.

A navigation raises events in this order:

1. `Navigating`. Set `Cancel` to stop here.
2. `Navigated`, when the new page arrives.
3. `LoadCompleted`, when the page finishes loading.

Your code and the page itself can both start a navigation. `Navigating` runs for both. A newer navigation replaces one that has not finished. Closing a window disposes the browsers in it.

### Every option

| Member | Default before a page | Effect |
| --- | --- | --- |
| `Source` | `null` | Setting `null` goes to `about:blank`. |
| `CanGoBack`, `CanGoForward` | `false` | Whether history has an entry. |
| `Navigate(uri, target, postData, headers)` | none | Sends a form body or extra headers, or targets a named frame. |
| `Refresh(true)` | none | Loads again without the cache. |

`InvokeScript` returns a `bool`, a `double`, a `string` or `null`. The browser is focusable, and it sends keys, text, the wheel and pointer input to the page. Ctrl+Tab stays with your app.

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| No factory is set | `InvalidOperationException` |
| The engine file is missing, or `RPF_SERVO_ENGINE_PATH` is not an existing full path | `InvalidOperationException` |
| `GoBack` or `GoForward` with no history | `InvalidOperationException` |
| A script argument that is not `null`, text, a character, `bool` or a number | `NotSupportedException` |
| A script that runs longer than 5 seconds | It fails. |
| A view over 4,096 screen pixels wide or high | `ArgumentOutOfRangeException` |
| The engine page crashes | `InvalidOperationException` |
| Use after `Dispose` | `ObjectDisposedException` |
| Use from another thread | `InvalidOperationException` |
| Close the window while a page dialog handler runs | `InvalidOperationException` |

`Navigating` has a `null` `Uri` for `NavigateToString`, `NavigateToStream`, `GoBack` and `GoForward`.

> [!WARNING]
> **Watch out: a host check can block your own calls.** The example above cancels those four calls. Allow a `null` `Uri` if you use them.

### Extend or replace it

- Set `PresentationRuntime.BrowserBackendFactory` before startup to use another engine. The SDK sets it only when it is empty.
- Pass a full path to `new ServoBrowserBackendFactory(path)` to choose the engine file in code.
- Set the environment variable `RPF_SERVO_DIAGNOSTICS` to `1` to turn on engine logging.

### Differences from WPF

- `Document` throws `NotSupportedException`.
- `ObjectForScripting` lets a page call your C# objects in WPF. Setting it throws `NotSupportedException`.
- Script arguments cannot be objects.
- There is no built-in file picker, permission prompt or sign-in box.
- The features of the Windows browser component that use [COM or ActiveX](../platform/interop.md) work only with Windows WPF.
- Website support is that of Servo, which does not cover every website.

### Source

- `src/RPF.PresentationFramework/BrowserFrontend.cs`
- `src/RPF.PresentationFramework/BrowserRuntimeRegistry.cs`
- `src/RPF.Browser.Servo/ServoBrowserBackend.cs`
- `src/RPF.Browser.Servo/ServoBrowserBackendFactory.cs`

## See also

- [Web browser engine](../platform/web-browser-engine.md)
- [Platforms](../platform/README.md)
