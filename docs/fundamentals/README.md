# Fundamentals

[Docs](../README.md) > Fundamentals

These pages teach the ideas that every RPF app uses. You do not need to know WPF before you start. Read [core concepts](../core-concepts.md) first.

Each page starts with the basics. More detailed material sits further down.

## How the pieces fit

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Xaml(["XAML"]):::view -->|"builds"| Window(["Application and windows"]):::view
    Window -->|"hold"| Tree(["Element trees and layout"]):::view
    Tree -->|"use"| Props(["Properties, events and commands"]):::vm
    Tree -->|"look up"| Looks(["Resources, styles, templates and themes"]):::model
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Read these first

Read these four pages in order. They explain how an app is put together.

| Page | What you learn |
| --- | --- |
| [XAML](xaml.md) | Describe a screen as markup and join it to C#. |
| [The application](application.md) | Start an app, share resources and shut it down. |
| [Windows](windows.md) | Open, close and size the windows of an app. |
| [Layout](layout.md) | Decide where controls go and how big they are. |

## Read these next

These pages explain how properties and events work. Many later features build on them.

| Page | What you learn |
| --- | --- |
| [Dependency properties](dependency-properties.md) | The property system behind styles, binding and animation. |
| [Attached properties](attached-properties.md) | Set a property that one class defines on another object. |
| [Routed events](routed-events.md) | Events that travel through the elements of a window. |
| [Commands](commands.md) | Share one action between menus, buttons and keys. |
| [Input](input.md) | Handle the keyboard, mouse, touch and pen. |
| [Focus and keyboard navigation](focus-and-keyboard-navigation.md) | Control which element receives keys. |

## Change how an app looks

| Page | What you learn |
| --- | --- |
| [Resources](resources.md) | Define a value once and use it in many places. |
| [Styles and triggers](styles-and-triggers.md) | Give many controls the same look, and react to changes. |
| [Control templates](templates.md) | Replace the visual parts of a control. |
| [Themes](themes.md) | Pick the built-in look of the controls. |

## Go deeper

| Page | What you learn |
| --- | --- |
| [Element trees](trees.md) | Walk the elements of a window and test what is under a point. |
| [Threading](threading.md) | Keep the screen responsive with background work. |
| [Navigation](navigation.md) | Move between pages inside one window. |
| [Localization](localization.md) | Show your app in other languages. |

## See also

- [Getting started](../getting-started/README.md)
- [Data binding](../data/README.md)
- [What RPF adds: observable properties and events](../reactive/README.md)
- [Controls](../controls/README.md)
