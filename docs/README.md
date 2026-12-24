# RPF documentation

Reactive Presentation Foundation (RPF) is a framework for building desktop applications in C# and XAML that run on Windows, Linux and macOS. These pages show you how to use it.

New to RPF? Read the [project overview](../README.md), then follow the path below.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    concepts(["1. Start here: core concepts"]):::view
    install(["2. Getting started: install RPF"]):::neutral
    first(["3. Getting started: build your first app"]):::neutral
    fundamentals(["4. Fundamentals: XAML and layout"]):::neutral
    data(["5. Data: data binding"]):::neutral
    reactive(["6. Reactive: observables"]):::neutral
    need{"What does your app need next?"}:::neutral
    controls(["Controls"]):::neutral
    graphics(["Graphics"]):::neutral
    documents(["Documents"]):::neutral
    platform(["Platform"]):::neutral
    reference(["API reference: every member"]):::neutral
    concepts --> install --> first --> fundamentals --> data --> reactive --> need
    need -->|"buttons, lists, input"| controls
    need -->|"drawing, animation, media"| graphics
    need -->|"text, printing, ink"| documents
    need -->|"systems, publishing"| platform
    controls --> reference
    graphics --> reference
    documents --> reference
    platform --> reference
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Start here

1. Read [core concepts](core-concepts.md). It explains the terms every page uses.
2. [Install RPF](getting-started/installation.md).
3. [Build your first app](getting-started/your-first-app.md).
4. Go deeper in [fundamentals](fundamentals/README.md). Start with [XAML](fundamentals/xaml.md) and [layout](fundamentals/layout.md).
5. Connect your screen to your data with [data binding](data/data-binding.md).
6. Learn what RPF adds in [observables in five minutes](reactive/observables-in-five-minutes.md).

> [!NOTE]
> **Core concepts are explained once.** Terms such as XAML, element, dependency property, data binding, observable and backend are defined on the [core concepts](core-concepts.md) page. The other pages use them without explaining them again.

Already have a WPF application? Read [migrate a WPF app](getting-started/migrate-a-wpf-app.md).

Want to run on Microsoft's WPF and on RPF's own runtime from one project? Read [switch between WPF and Portable](getting-started/switch-between-wpf-and-portable.md).

> [!TIP]
> **Looking for a setting?** [Project options](getting-started/project-options.md) lists every SDK property, item, run-time switch and environment variable on one page.

## Two levels on every page

Each page serves two readers.

| Part of the page | Who it is for | What it holds |
| --- | --- | --- |
| The top, down to "Go deeper" | Someone new to the feature | The smallest example, the common tasks and the traps |
| "Go deeper" | An experienced developer | How it works inside, every option with its default, exceptions, threading, performance, how to extend it, differences from WPF and the source files |

Stop at "Go deeper" if you only need to use the feature. The [API reference](reference/README.md) then lists every member of every type.

## Find a topic

Each area has its own folder. The first pages in each folder teach the basics. Later pages go deeper.

| Area | What it covers |
| --- | --- |
| [Getting started](getting-started/README.md) | Install the SDK, build an app, choose a backend, publish, and fix common problems |
| [Fundamentals](fundamentals/README.md) | XAML, the application and its windows, dependency properties, routed events, commands, input, layout, resources, styles, templates and threading |
| [Data](data/README.md) | Data binding, converters, collections, collection views, data templates and validation |
| [Reactive](reactive/README.md) | What RPF adds to WPF: observables for every property and event, and scheduling on the UI thread |
| [Controls](controls/README.md) | One page for each control, from `Button` to `DataGrid` |
| [Graphics](graphics/README.md) | Shapes, brushes, transforms, images, effects, animation, text, 3D and media |
| [Documents](documents/README.md) | Flow documents, rich text editing, fixed documents, printing and ink |
| [Platform](platform/README.md) | Windows, Linux and macOS, accessibility, the clipboard, native libraries, Native AOT and the architecture |
| [API reference](reference/README.md) | Every public type, grouped by namespace, with what it is for and its main members |
| [Comparisons](comparisons/README.md) | RPF beside WPF, Avalonia, Uno Platform, .NET MAUI and WinUI, and beside ReactiveUI |
| [Missing WPF API](missing-api-by-assembly.md) | The WPF types and members RPF does not have yet |

[Performance](performance.md) compares the speed of RPF with WPF. The [glossary](glossary.md) defines each term in one line.

## How to read the boxes

Every page uses the same four boxes. Each box holds one idea.

| Box | It starts with | What it tells you |
| --- | --- | --- |
| Note | A plain statement | A rule you must know to use the feature correctly |
| Tip | A plain statement | The recommended way, or a better choice than the one described |
| Warning | **Watch out** | A trap: code that compiles but fails, or behaves differently from what you expect |
| Important | **Limit** | Something RPF does not do, or does only on one backend or system |

> [!WARNING]
> **Watch out: this is what a trap looks like.** Read every Watch out box on a page before you copy its code.

## How the pages are written

Each page covers one feature or one control. It starts with what the feature is and the smallest example that works. Common tasks come next. Advanced material is further down the page, under its own headings.

A page states the limits of a feature where RPF does not yet match WPF.
