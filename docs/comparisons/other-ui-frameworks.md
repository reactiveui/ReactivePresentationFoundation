# RPF and other .NET desktop UI frameworks

[Docs](../README.md) > [Comparisons](README.md) > Other UI frameworks

**In one line:** Compare RPF with other .NET desktop UI frameworks, and choose one for your app.

Reactive Presentation Foundation (RPF) is for people who want the Windows Presentation Foundation (WPF) API on Windows, Linux and macOS. This page compares RPF with WPF, Avalonia, Uno Platform, .NET Multi-platform App UI (.NET MAUI) and WinUI 3.

> [!NOTE]
> **RPF is a development preview.** The other five frameworks are released products. If you need a finished framework today, choose one of them.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    windows{"Must it run on Windows only?"}:::neutral
    look{"A new app with the current Windows look?"}:::neutral
    xpfNeed{"A WPF app for macOS or Linux, in production?"}:::neutral
    rpfNeed{"WPF API on three desktop systems, open source, preview accepted?"}:::neutral
    winui{"Do you know WinUI XAML?"}:::neutral
    phone{"A phone app that also runs on Windows and Mac?"}:::neutral
    winuiResult(["WinUI 3"]):::neutral
    wpfResult(["WPF"]):::neutral
    xpfResult(["Avalonia XPF"]):::neutral
    rpfResult(["RPF"]):::view
    unoResult(["Uno Platform"]):::neutral
    mauiResult([".NET MAUI"]):::neutral
    newResult(["New app for desktop, maybe phones or web: Avalonia or Uno Platform"]):::neutral
    windows -->|"yes"| look
    look -->|"yes"| winuiResult
    look -->|"no, I have or want WPF"| wpfResult
    windows -->|"no"| xpfNeed
    xpfNeed -->|"yes"| xpfResult
    xpfNeed -->|"no"| rpfNeed
    rpfNeed -->|"yes"| rpfResult
    rpfNeed -->|"no"| winui
    winui -->|"yes, and I want more systems"| unoResult
    winui -->|"no"| phone
    phone -->|"yes"| mauiResult
    phone -->|"no"| newResult
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Choose a framework

Answer these three questions first.

1. **Where must your app run?** Cross off each framework that does not reach all your systems, including phones and web browsers.
2. **Do you already have WPF code?** If you do, count how much of it you can afford to rewrite.
3. **How much risk can you take?** A preview can have missing features and can change between versions.

Then find your case.

| Your case | Good choice | Why |
| --- | --- | --- |
| Windows only, and you have or want WPF | WPF | It is the original, with the Visual Studio designer. |
| Windows only, new app with the current Windows look | WinUI 3 | Microsoft recommends it for new Windows desktop apps. |
| A new app for desktop, and maybe phones or web | Avalonia or Uno Platform | Both are released and reach all of these. |
| A phone app that also runs on Windows and Mac | .NET MAUI | It uses the native controls of each system. It does not target Linux. |
| You know WinUI XAML and want more systems | Uno Platform | It uses the WinUI API. |
| A WPF app that must run on macOS or Linux, in production | Avalonia XPF | It is a commercial product made to run WPF apps on other systems. |
| You want the WPF API on three desktop systems, open source, and you accept a preview | RPF | It keeps WPF namespaces, classes and XAML, and adds reactive members. |

A reactive member is a method that returns an [observable](../reactive/observables-in-five-minutes.md) for a property or event. See [Reactive RPF](../reactive/README.md).

Another framework is the better choice than RPF when any of these is true.

- **You need phones or a web browser.** RPF targets desktop systems only.
- **You need a finished, stable framework.** RPF is still changing.
- **You need a visual designer that matches what ships.** RPF's `Portable` backend has no designer parity.
- **You need all of WPF XAML.** RPF's `Portable` XAML compiler accepts only a fixed list of elements and attributes.
- **You need a trimmed or Native AOT app.** A portable RPF app cannot be published that way. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).
- **Your Linux users have an X11 session only.** RPF opens windows through [Wayland](../platform/linux.md) and has no X11 support. X11 is an older Linux display system.


## Check where each one runs

| Framework | Windows | macOS | Linux | Phones | Web browser |
| --- | --- | --- | --- | --- | --- |
| RPF | Yes | Yes, early | Yes, Wayland only | No | No |
| WPF | Yes | No | No | No | No |
| Avalonia | Yes | Yes | Yes, X11. Wayland is an optional package. | Android, iOS | Yes (WebAssembly) |
| Uno Platform | Yes | Yes | Yes, X11 or framebuffer | Android, iOS | Yes (WebAssembly) |
| .NET MAUI | Yes | Yes, through Mac Catalyst | Not listed | Android, iOS | No |
| WinUI 3 | Windows 10 version 1809 or later | No | No | No | No |

WebAssembly is a format that lets compiled code run in a web browser. Mac Catalyst is Apple's way to run an iPad-style app on a Mac.

## Check whether your WPF code runs

RPF, WPF and Avalonia XPF use WPF's XAML. The others each have their own version. The names look alike, but the files are not always interchangeable.


| Framework | Markup | Does existing WPF code run unchanged? |
| --- | --- | --- |
| RPF | WPF XAML | Partly. The API and namespaces match, but you rebuild with the RPF SDK, and the `Portable` backend has gaps. |
| WPF | WPF XAML | Yes. |
| Avalonia | Avalonia XAML, intentionally close to WPF | No. Styling, the property system, events and some controls differ. |
| Avalonia XPF | WPF XAML | Mostly. You change the SDK and rebuild. Windows-specific code needs replacements. |
| Uno Platform | WinUI XAML | No. You port it, and some WPF APIs are missing or partial. |
| .NET MAUI | MAUI XAML | No. It has its own controls. |
| WinUI 3 | WinUI XAML | No. Controls, windows and features such as data triggers differ. |

Avalonia XPF is a separate product from Avalonia. It is commercial and licensed per app and per platform.

> [!WARNING]
> **Watch out: "XAML" is not one language.** A WPF file can fail to compile in another framework, or in RPF's `Portable` backend. Try your own windows before you decide.

## Compare drawing, license and maturity

A renderer is the part that turns your controls into pixels. Several frameworks use the [Skia](../graphics/rendering.md) graphics library for this.

| Framework | How it draws | License | Maturity |
| --- | --- | --- | --- |
| RPF | `Portable`: Skia. `WindowsWpf`: Microsoft's WPF renderer. | MIT | Development preview |
| WPF | Its own vector renderer, using graphics hardware. Windows only. | MIT | Released since 2006 |
| Avalonia | Its own rendering engine, with Skia by default | MIT. XPF is commercial. | Released. The project calls it production ready. |
| Uno Platform | Skia by default | Apache 2.0 | Released |
| .NET MAUI | The native controls of each system | MIT | Released |
| WinUI 3 | The Windows composition layer, on DirectX | MIT | Released |

MIT and Apache 2.0 are open source licenses. DirectX is the Windows graphics system.

## Compare the tools

A designer shows your window while you edit its XAML. Hot Reload applies a code or markup change to a running app.

| Framework | What you get |
| --- | --- |
| RPF | Preview plugins for JetBrains Rider and Visual Studio Code are [in the repository](../../Plugins/README.md). Their picture is not identical to the Visual Studio designer. |
| WPF | The Visual Studio XAML designer. |
| Avalonia | Extensions with a previewer for Visual Studio and Visual Studio Code. A third-party plugin for Rider. |
| Uno Platform | Extensions for Visual Studio, Visual Studio Code and Rider. Hot Reload. Hot Design, a designer that works on the running app and needs an Uno Platform account. |
| .NET MAUI | Visual Studio and Visual Studio Code support, with Hot Reload. No XAML designer. |
| WinUI 3 | Visual Studio with Hot Reload and live inspection tools. No XAML designer. |

> [!IMPORTANT]
> **Limit: the designer can use another backend.** For a `-windows` project, the Visual Studio designer uses Microsoft's WPF, even if you ask for `Portable`. What you see there can differ from the running app.

## Compare speed

> [!IMPORTANT]
> **Limit: speed is compared only with WPF.** This repository holds no measurement of RPF against Avalonia, Uno Platform, .NET MAUI or WinUI 3. Measure your own app before you choose on speed.

See [Performance](../performance.md) for the WPF comparison and its conditions.

## Sources

Facts about other frameworks change. Check the linked pages for the current state.

- **WPF:** [overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/), [repository and license](https://github.com/dotnet/wpf)
- **Avalonia:** [introduction](https://docs.avaloniaui.net/docs/welcome), [supported platforms](https://docs.avaloniaui.net/docs/supported-platforms), [moving from WPF](https://docs.avaloniaui.net/docs/migration/wpf), [IDE setup](https://docs.avaloniaui.net/docs/get-started/set-up-your-ide), [repository and license](https://github.com/AvaloniaUI/Avalonia), [Avalonia XPF](https://avaloniaui.net/xpf)
- **Uno Platform:** [introduction](https://platform.uno/docs/articles/intro.html), [desktop with Skia](https://platform.uno/docs/articles/features/using-skia-desktop.html), [moving from WPF](https://platform.uno/docs/articles/wpf-migration.html), [Hot Design](https://platform.uno/docs/articles/studio/Hot%20Design/hot-design-overview.html), [repository and license](https://github.com/unoplatform/uno)
- **.NET MAUI:** [what it is](https://learn.microsoft.com/en-us/dotnet/maui/what-is-maui), [supported platforms](https://learn.microsoft.com/en-us/dotnet/maui/supported-platforms), [Visual Studio XAML designer support](https://learn.microsoft.com/en-us/visualstudio/xaml-tools/creating-a-ui-by-using-xaml-designer-in-visual-studio), [repository and license](https://github.com/dotnet/maui)
- **WinUI 3:** [overview](https://learn.microsoft.com/en-us/windows/apps/winui/winui3/), [visual layer](https://learn.microsoft.com/en-us/windows/apps/develop/composition/visual-layer), [design tools](https://learn.microsoft.com/en-us/windows/apps/develop/ui/xaml-runtime-design-tools), [moving from WPF](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/migrate-to-windows-app-sdk/wpf-patterns-winui3), [repository and license](https://github.com/microsoft/microsoft-ui-xaml)

## See also

- [Getting started](../getting-started/README.md)
- [RPF and ReactiveUI](reactiveui.md)
- [Platforms and architecture](../platform/README.md)
- [Project overview](../../README.md)
