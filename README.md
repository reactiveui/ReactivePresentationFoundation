<div align="center">

<a href="https://github.com/reactiveui/ReactivePresentationFoundation">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/reactiveui/ReactivePresentationFoundation/main/assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/reactiveui/ReactivePresentationFoundation/main/assets/branding/rpf-logo-light.png">
  <img alt="Reactive Presentation Foundation" src="https://raw.githubusercontent.com/reactiveui/ReactivePresentationFoundation/main/assets/branding/rpf-logo-light.png" width="128">
</picture>
</a>

# Reactive Presentation Foundation

**Build once. Run everywhere. Reactively. The WPF API on Windows, Linux and macOS.**

[![Build](https://img.shields.io/github/actions/workflow/status/reactiveui/ReactivePresentationFoundation/ci-build.yml?branch=main&label=build&logo=githubactions&logoColor=white)](https://github.com/reactiveui/ReactivePresentationFoundation/actions/workflows/ci-build.yml)
[![License](https://img.shields.io/github/license/reactiveui/ReactivePresentationFoundation?color=blue)](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/LICENSE)
[![Discussions](https://img.shields.io/badge/discussions-ask%20a%20question-8A2BE2?logo=github&logoColor=white)](https://github.com/reactiveui/ReactivePresentationFoundation/discussions)

</div>

Reactive Presentation Foundation (RPF) is a framework for building desktop applications in C#. You describe your windows in XAML, a markup language for user interfaces. You write the behavior in C#. The same XAML and C# run on Windows, Linux and macOS.

RPF uses the same public API as Windows Presentation Foundation (WPF), Microsoft's desktop framework for Windows. Code written for WPF keeps its namespaces, its class names and its XAML. RPF then adds reactive members, so you can treat any property or event as a stream of values.

> [!TIP]
> **Why RPF?** WPF runs on Windows only. RPF gives you the same API on Windows, Linux and macOS, and adds a typed stream for every property and event. You keep what you know about WPF and gain two things WPF does not have.

> [!NOTE]
> **RPF is a development preview.** The WPF API is present, but some features are not finished. Each feature page lists its limits.

**New to WPF?** Read [core concepts](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/core-concepts.md) first. It explains the ideas every RPF and WPF application uses, such as XAML, data binding and observables, once. The other pages use those terms without explaining them again.

## A short history of WPF

Microsoft released WPF in 2006 as part of .NET Framework 3.0. WPF brought four ideas that desktop frameworks still use:

- **XAML.** You describe a window as a tree of elements, such as a `Grid` holding a `Button`, instead of writing code to create each one.
- **Data binding.** A binding is a link between a property of a control and a property of your data. When one changes, the other updates.
- **Styles and templates.** A style sets the look of many controls at once. A template replaces the whole appearance of a control without changing how it behaves.
- **Retained drawing.** You say what is on screen. The framework decides when and how to redraw it.

Microsoft made WPF open source in 2018 and moved it to modern .NET in 2019. WPF still runs only on Windows. It draws through DirectX and depends on parts of the Windows operating system.

## How RPF expands on WPF

RPF keeps the WPF API and removes the tie to Windows. With WPF, your app reaches one operating system. With RPF, the same app reaches three.

![WPF takes your app to Windows only. RPF takes the same XAML and C# to Windows, Linux and macOS, and adds reactive streams.](docs/images/overview/wpf-and-rpf.jpg)

| WPF | RPF |
| --- | --- |
| Runs on Windows | Runs on Windows, Linux and macOS |
| Draws through DirectX | Draws through Skia, a graphics library that works on every desktop operating system |
| Properties and events use callbacks and event handlers | Every public property and event also has a typed observable |
| Compiles XAML to a binary format that it reads at run time | Compiles XAML to C# at build time |
| One implementation | Two backends from one project: Microsoft's WPF, or RPF's portable runtime |

A backend is the implementation that runs your user interface. The `WindowsWpf` backend is Microsoft's WPF. The `Portable` backend is RPF's own runtime. One MSBuild property, `RPFBackend`, chooses between them. You write the project once, and the backend decides which operating systems it can run on.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    App(["Your project<br/>XAML and C#"]):::vm --> Sdk(["RPF.Sdk"]):::model
    Sdk -->|"RPFBackend=WindowsWpf"| Wpf(["Microsoft's WPF"]):::model
    Sdk -->|"RPFBackend=Portable"| Portable(["RPF portable runtime"]):::model
    Wpf --> Windows(["Windows"]):::view
    Portable --> Windows
    Portable --> Linux(["Linux"]):::view
    Portable --> MacOS(["macOS"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Why RPF is the better choice

### 1. Your application runs on three operating systems, not one

A WPF application runs on Windows. To reach Linux or macOS, you must rewrite its user interface in another framework.

With RPF you keep the XAML, the C# and the WPF API. The portable backend opens windows on Windows, on Linux through Wayland and on macOS through Cocoa.

### 2. You keep what you know, and what you have

RPF uses the WPF namespaces, such as `System.Windows.Controls`. A `Button` is still a `Button`. A binding is still a binding. Tutorials, books and answers written for WPF still apply.

On Windows, the same project can still build against Microsoft's WPF. So you can move an existing application one step at a time and compare the two backends as you go.

### 3. Every property and event is a stream

An observable is a stream of values that arrive over time. RPF generates a typed observable for every public dependency property and event. WPF has nothing like it.

Here is the same job done both ways: show a greeting that follows a text box.

**WPF: an event handler you must remember to remove**

```csharp
public MainWindow()
{
    InitializeComponent();
    greeting.Text = $"Hello, {nameBox.Text}";      // set the first value by hand
    nameBox.TextChanged += OnNameChanged;          // then listen for changes
    Closed += (_, _) => nameBox.TextChanged -= OnNameChanged;
}

private void OnNameChanged(object sender, TextChangedEventArgs e) =>
    greeting.Text = $"Hello, {nameBox.Text}";
```

**RPF: one stream that starts with the current value**

```csharp
using System.Windows.Controls;
using ReactiveUI.Primitives;

IDisposable subscription = nameBox
    .ObserveText()                                  // the current text, then every change
    .Subscribe(text => greeting.Text = $"Hello, {text}");
```

| | WPF event handler | RPF observable |
| --- | --- | --- |
| First value | You set it by hand | Arrives when you subscribe |
| Value type | You read it back from the control | Typed for you, here a `string` |
| Clean-up | Remove each handler yourself | Dispose one subscription |
| Combine with other values | Write the logic in each handler | Combine, filter and delay streams |

The reactive members work on both backends, so you can use them in a Windows-only application too.

### 4. The build catches mistakes

RPF creates the reactive members and the code for your XAML when you build. They do not search your types at run time. A mistake in your XAML shows up when you build, not when a user opens the window.

### 5. It is open, and it is C#

RPF is open source under the MIT license. Its windows, input, layout and drawing are written in C#. You can read the code that draws your button, step into it with a debugger and change it.

### How the speed compares

One test compares RPF's portable backend with WPF. It runs the same dashboard application on both, on Windows with .NET 10, showing 16, 64 and 256 sensors.

| Work | WPF | RPF | Result |
| --- | ---: | ---: | --- |
| Update bound values, 16 sensors | 101.83 μs | 59.95 μs | RPF about 41% faster |
| Update bound values, 64 sensors | 283.80 μs | 203.34 μs | RPF about 28% faster |
| Update bound values, 256 sensors | 918.50 μs | 850.25 μs | RPF about 7% faster |
| Lay out the window, 16 sensors | 11.61 μs | 13.39 μs | RPF about 15% slower |
| Lay out the window, 256 sensors | 12.30 μs | 13.80 μs | RPF about 12% slower |

RPF updates bound values faster than WPF in this test and lays out the window a little slower. Earlier RPF builds were slower on both, and the layout result at 64 sensors showed no clear difference. No test compares RPF with WPF on Linux or macOS, because WPF does not run there. No speed comparison with Avalonia, Uno Platform, WinUI or .NET MAUI is recorded.

[Performance](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/performance.md) has every figure, the test conditions and the limits of the test.

### When to stay with WPF alone

RPF is a development preview. Stay with WPF for now if your application ships only on Windows and depends on features listed under [what RPF does not do](#what-rpf-does-not-do). You can still add the reactive members, because they work with Microsoft's WPF.

## Quick start

You need the .NET 11 SDK and the .NET 10 runtime. The XAML compiler runs on .NET 10.

1. Install the `RPF.Sdk` package and its matching runtime packages. See [installation](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/installation.md).
2. Create a project that names the SDK. Replace `VERSION` with the version you installed:

   ```xml
   <Project Sdk="RPF.Sdk/VERSION">
     <PropertyGroup>
       <OutputType>WinExe</OutputType>
       <TargetFramework>net11.0</TargetFramework>
       <UseWPF>true</UseWPF>
       <ImplicitUsings>enable</ImplicitUsings>
     </PropertyGroup>
   </Project>
   ```

   > [!IMPORTANT]
   > **Limit: a portable app needs `ImplicitUsings`.** The startup code that the SDK adds does not build without it.

3. Add your XAML and C#, then run the application:

   ```sh
   dotnet run
   ```

[Your first app](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/your-first-app.md) builds a complete window step by step. If you already have a WPF application, read [migrate a WPF app](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/migrate-a-wpf-app.md).

## Switch between Microsoft's WPF and the portable runtime

One project builds for either backend. You do not keep two projects or two sets of package references. Set the `RPFBackend` property and the SDK swaps the libraries for you.

```sh
dotnet run -p:RPFBackend=WindowsWpf   # Microsoft's WPF libraries, Windows only
dotnet run -p:RPFBackend=Portable     # RPF's own libraries, Windows, Linux and macOS
```

To fix the choice, put it in the project file:

```xml
<PropertyGroup>
  <RPFBackend>Portable</RPFBackend>
</PropertyGroup>
```

| What changes | `WindowsWpf` | `Portable` |
| --- | --- | --- |
| Libraries your code compiles against | Microsoft's `PresentationFramework`, `PresentationCore` and `WindowsBase` | RPF's own assemblies with the same names and the same API |
| XAML compiler | Microsoft's | RPF's portable XAML compiler |
| Reactive members | Yes, from `RPF.Reactive` | Yes, built in |
| `RPF_PORTABLE` symbol for `#if` | Not defined | Defined |
| Runs on | Windows | Windows, Linux and macOS |

When you set nothing, the SDK chooses. A `-windows` target framework built on Windows, or published for a `win-` runtime, gets `WindowsWpf`. Everything else gets `Portable`.

> [!WARNING]
> **Watch out: your own control libraries must switch too.** Build each library with `RPF.Sdk`, so it follows the backend of the app. A library compiled only against Microsoft's WPF can load on `Portable` in some cases, but that support is partial. See [precompiled WPF assemblies](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/precompiled-wpf-assemblies.md).

> [!IMPORTANT]
> **Limit: the two backends do not accept the same XAML yet.** The portable XAML compiler accepts a fixed list of elements and attributes. XAML that builds on `WindowsWpf` can fail on `Portable` with `RPF1001`. Create those elements in C#.

[Switch between WPF and Portable](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/switch-between-wpf-and-portable.md) shows how to make one project build both ways, switch your libraries with it, and keep code for one backend apart. [Backends and platforms](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/backends-and-platforms.md) has the rules the SDK uses to choose.

## SDK settings at a glance

Every setting goes in your project file, inside a `PropertyGroup`. You can also pass one on the command line with `-p:Name=Value`.

| Setting | Default | Values | What it does |
| --- | --- | --- | --- |
| `UseWPF` | Not set | `true` | Builds your XAML and adds the UI packages. Every RPF app sets it. |
| `OutputType` | `Library` | `WinExe`, `Exe`, `Library` | `WinExe` or `Exe` makes an app. `Library` makes a control library. |
| `TargetFramework` | None | `net10.0`, `net11.0`, with `-windows` or `-macos` | Picks the .NET version. The ending affects the backend. A Mac adds `-macos` for an app. |
| `RPFBackend` | Chosen by the SDK | `Portable`, `WindowsWpf` | Picks what runs and draws the app. |
| `RPFEnableMedia` | `true` | `true`, `false` | Audio and video support. |
| `RPFEnableViewport3D` | `true` | `true`, `false` | 3D drawing with `Viewport3D`. |
| `RPFEnableWebBrowser` | `true` | `true`, `false` | `WebBrowser` support. |
| `RPFUseMacTargetFramework` | `true` for an app built on a Mac | `true`, `false` | Builds the app for macOS, so that it can open windows there. |
| `RPFEnableLinuxDbus` | Off | `true` | Linux D-Bus messaging between programs. |
| `RPFEnableLinuxAtSpi` | Off | `true` | Linux screen reader support. |
| `ApplicationIcon` | The RPF icon | Path to an `.ico` file | The icon of your program file. |
| `RPFVersion` | The SDK's version | A package version | The version of the RPF packages the SDK adds. |

The media, 3D and browser settings apply to `Portable` apps. Set one to `false` to leave that feature out.

There are more: native file settings, a splash screen item, package items for one backend, run-time switches and environment variables. [Project options](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/project-options.md) lists every one, with its default and values.

## Documentation

| Area | What you get | Read more |
| --- | --- | --- |
| Fundamentals | XAML, dependency properties, routed events, commands, layout, resources, styles and templates | [Fundamentals](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/README.md) |
| Data | Data binding, converters, validation, collection views and data templates | [Data](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/data/README.md) |
| Reactive | Typed observables for properties and events, and scheduling on the UI thread | [Reactive](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/reactive/README.md) |
| Controls | Buttons, text boxes, lists, grids, menus, tabs, dialogs and more, with one page for each control | [Controls](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/controls/README.md) |
| Graphics | Shapes, brushes, transforms, images, effects, animation, text, 3D and media | [Graphics](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/graphics/README.md) |
| Documents | Flow documents, rich text editing, fixed documents, printing and ink | [Documents](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/documents/README.md) |
| Platform | Windows, Linux and macOS support, accessibility, the clipboard, drag and drop, and Native AOT | [Platform](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/README.md) |
| API reference | Every public type, grouped by namespace, with what it is for and its main members | [API reference](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/reference/README.md) |
| Comparisons | RPF beside WPF, Avalonia, Uno Platform, .NET MAUI and WinUI, and beside ReactiveUI | [Comparisons](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/comparisons/README.md) |

The [documentation home](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/README.md) lists every page. The [glossary](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/glossary.md) defines each term in one line.

## What RPF does not do

- The XAML compiler for the portable backend accepts a set list of elements and properties. You create the others in C#. See [XAML](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/xaml.md).
- A portable application cannot yet be published trimmed, as Native AOT or as a single file.
- Some WPF types have unfinished behavior on the portable backend. Each feature page lists its limits.
- Some WPF types exist only to reach Windows itself, such as `WindowsFormsHost`, which needs the `WindowsWpf` backend, and the Direct3D surface of `D3DImage`, which works only on Windows. See [interop](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/interop.md).
- The web browser, media playback and some Linux features need extra native libraries. See [native dependencies](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/native-dependencies.md).

## Core team

<table>
  <tbody>
    <tr>
      <td align="center" valign="top">
        <img width="100" height="100" src="https://github.com/ChrisPulman.png?s=150">
        <br>
        <a href="https://github.com/ChrisPulman">Chris Pulman</a>
        <p>London, UK</p>
      </td>
      <td align="center" valign="top">
        <img width="100" height="100" src="https://github.com/glennawatson.png?s=150">
        <br>
        <a href="https://github.com/glennawatson">Glenn Watson</a>
        <p>Melbourne, Australia</p>
      </td>
    </tr>
  </tbody>
</table>

## Contribute

Reactive Presentation Foundation is part of [ReactiveUI](https://github.com/reactiveui) and is released under the [MIT license](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/LICENSE). External engines and libraries have their own licenses. We welcome contributions of every size, from bug reports and documentation to features and tests.

- **Questions:** ask in [GitHub Discussions](https://github.com/reactiveui/ReactivePresentationFoundation/discussions).
- **Bugs and feature requests:** open a [GitHub issue](https://github.com/reactiveui/ReactivePresentationFoundation/issues/new/choose).
- **Larger changes:** open an issue or discussion first, so we can agree on the approach before you start.
- **Contributor guide:** read [reactiveui.net/contribute](https://www.reactiveui.net/contribute/) for [building and testing](https://www.reactiveui.net/contribute/building-and-testing/) and [pull requests](https://www.reactiveui.net/contribute/pull-requests/).

### Coding standards

Every pull request must meet these standards. The build checks most of them.

- Follow the [ReactiveUI C# style guide](https://www.reactiveui.net/contribute/software-style-guide/code-style/).
- The repository's `.editorconfig` and the StyleSharp, PerformanceSharp and SecuritySharp analyzers run on every build. Fix each finding in the code. Do not suppress it or relax the `.editorconfig`.
- Add tests for every bug fix and new feature.
- Document public APIs with XML documentation comments.
- Write commit messages in the [Conventional Commits](https://www.reactiveui.net/contribute/software-style-guide/commit-message-convention/) format.
- Follow the [Code of Conduct](https://github.com/reactiveui/.github/blob/main/CODE_OF_CONDUCT.md).

### Support the project

- Sponsor the maintainers on GitHub Sponsors: [reactivemarbles](https://github.com/sponsors/reactivemarbles), [glennawatson](https://github.com/sponsors/glennawatson) and [chrispulman](https://github.com/sponsors/chrispulman).
- Ask your employer to support open source, for example with the [balanced employee IP agreement](https://github.com/github/balanced-employee-ip-agreement).

## Sponsors

[JetBrains](https://www.jetbrains.com/) gives ReactiveUI's maintainers licences for its tools through its
[open source support programme](https://www.jetbrains.com/community/opensource/).
[Anthropic](https://www.anthropic.com/) supports them with [Claude](https://claude.com/) through
[Claude for Open Source](https://claude.com/contact-sales/claude-for-oss).
[OpenAI](https://openai.com/) supports them with [Codex](https://openai.com/codex/) through
[Codex for Open Source](https://developers.openai.com/community/codex-for-oss).
[Snyk](https://snyk.io/) gives the maintainers access to security tools through its
[Secure Developer Program](https://snyk.io/open-source/).

[![JetBrains](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/jetbrains.svg)](https://www.jetbrains.com/)
[![Claude by Anthropic](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/claude.svg)](https://claude.com/)
[![OpenAI](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/openai.svg)](https://openai.com/codex/)
[![Sponsored by Snyk](https://raw.githubusercontent.com/reactiveui/website/e37a112f97ea2e9ea54b21bb7ed9e56df034d618/docs/images/sponsors/snyk.svg)](https://snyk.io/)

See [our sponsors](https://www.reactiveui.net/sponsors/) for more information.
JetBrains, Claude, Anthropic, OpenAI and Codex names and logos are trademarks of their respective owners.
Snyk and the Snyk logo are trademarks of Snyk Ltd.
