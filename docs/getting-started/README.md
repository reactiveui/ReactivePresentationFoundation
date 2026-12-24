# Getting started

[Docs](../README.md) > Getting started

Reactive Presentation Foundation (RPF) lets you build desktop apps with XAML and C#. These pages take you from an empty folder to a published app.

RPF uses the same XAML and class names as Windows Presentation Foundation (WPF). It can run your app on Windows, Linux and macOS.

You do not need to build RPF yourself. You [add its SDK](installation.md) to your project.

> [!IMPORTANT]
> **Limit: development preview.** RPF aims to match WPF, but some features are partial.

## Pages

| Page | What you learn |
| --- | --- |
| [Install the SDK](installation.md) | What to install and how your project finds the RPF packages. |
| [Build your first app](your-first-app.md) | Write a window, handle a button click and react to typing. |
| [Migrate a WPF app](migrate-a-wpf-app.md) | Move an existing WPF project to RPF. |
| [Build and publish](build-and-publish.md) | Build, run and package your app for other computers. |
| [Set up Linux](linux-setup.md) | Install the libraries and fonts a Linux computer needs. |
| [Editors and designers](editors-and-designers.md) | Use Visual Studio, Rider or VS Code, and preview XAML. |
| [Troubleshooting](troubleshooting.md) | Fix build errors and startup problems. |
| [Backends and platforms](backends-and-platforms.md) | Choose what draws your app and where it runs. |
| [Switch between WPF and Portable](switch-between-wpf-and-portable.md) | Build one project on Microsoft's WPF or on RPF's runtime, and switch your libraries with it. |
| [Target frameworks](target-frameworks.md) | Choose the .NET version, including more than one. |
| [Project options](project-options.md) | Look up the SDK settings and the packages it adds. |

## How the pieces fit

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Install(["Install the SDK"]):::neutral --> Write(["Write or migrate an app"]):::vm
    Write --> Choose(["Choose backend and target"]):::model
    Choose --> Publish(["Build and publish"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Reading order

If you are new, read these in order:

1. [Install the SDK](installation.md)
2. [Build your first app](your-first-app.md)
3. [Build and publish](build-and-publish.md)

Read [Set up Linux](linux-setup.md) as well if your app runs on Linux. Keep [Troubleshooting](troubleshooting.md) for when something fails.

If you already have a WPF app, start with [Migrate a WPF app](migrate-a-wpf-app.md) after you install the SDK.

## See also

- [Core concepts](../core-concepts.md): the terms every page uses.
- [Fundamentals](../fundamentals/README.md): XAML, windows, properties and events.
- [Controls](../controls/README.md): buttons, text boxes, grids and more.
- [Reactive features](../reactive/README.md): what RPF adds to WPF.
- [Glossary](../glossary.md)
