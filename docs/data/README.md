# Data

[Docs](../README.md) > Data

These pages show you how to connect your user interface to your data. The main tool is [data binding](data-binding.md).

## Pages in this folder

| Page | What you learn |
|---|---|
| [Data binding](data-binding.md) | Your first binding, the data context, direction, timing and formatting. |
| [Binding sources](binding-sources.md) | Bind to another element, to a parent, to a resource or to a static member. |
| [Value converters](value-converters.md) | Change a value on its way between your data and the screen. |
| [Collections](collections.md) | Show lists that update when items are added or removed. |
| [Data templates](data-templates.md) | Decide how each data object looks. |
| [Validation](validation.md) | Check what the user types and show errors. |
| [Collection views](collection-views.md) | Sort, filter and group a list, and track the selected item. |
| [Multi and priority bindings](multi-and-priority-bindings.md) | Build one value from many, or show a quick value first. |
| [Data providers](data-providers.md) | Load data from a method or from XML. |
| [Debugging bindings](debugging-bindings.md) | Find out why a binding shows nothing. |
| [Compiled bindings](compiled-bindings.md) | Bindings that the build checks and that use no reflection. |

## How the pieces fit

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Data(["Your data,<br/>providers"]):::vm
    View(["Collection views"]):::model
    Binding(["Bindings,<br/>converters,<br/>validation"]):::model
    Screen(["Elements and<br/>data templates"]):::view
    Data -->|"lists"| View
    View --> Binding
    Data -->|"single values"| Binding
    Binding --> Screen
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Where to start

If you are new, read these pages in order:

1. [Data binding](data-binding.md)
2. [Collections](collections.md)
3. [Data templates](data-templates.md)
4. [Value converters](value-converters.md)
5. [Validation](validation.md)

Read the other pages when you need them.

## Portable builds

Several pages mention portable builds. See [backends and platforms](../getting-started/backends-and-platforms.md).

> [!IMPORTANT]
> **Limit: only part of WPF's XAML compiles.** When the compiler meets something it does not support, the build fails with a message. Each page lists these cases.

## See also

- [XAML](../fundamentals/xaml.md)
- [Observable properties and events](../reactive/README.md)
- [Items control](../controls/items-control.md)
