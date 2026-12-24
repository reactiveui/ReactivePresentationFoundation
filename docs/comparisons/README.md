# Comparisons

[Docs](../README.md) > Comparisons

Use these pages to see if RPF fits your app. They also show how it works with other tools.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    wpf(["WPF: Windows only"]):::neutral
    rpf(["RPF: Windows, Linux and macOS"]):::view
    xpf(["Avalonia XPF: commercial"]):::neutral
    reactiveui(["ReactiveUI: view models"]):::neutral
    others(["Avalonia, Uno Platform, .NET MAUI, WinUI 3"]):::neutral
    wpf -->|"same API and XAML"| rpf
    wpf -->|"runs WPF apps elsewhere"| xpf
    rpf -->|"used together with"| reactiveui
    rpf -->|"alternatives without WPF XAML"| others
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

| Page | What it answers |
| --- | --- |
| [RPF and other .NET desktop UI frameworks](other-ui-frameworks.md) | Should I use RPF, Windows Presentation Foundation (WPF), Avalonia, Uno Platform, .NET MAUI or WinUI 3? |
| [RPF reactive members and ReactiveUI](reactiveui.md) | What is the difference, and how do I use both? |
| [Performance](../performance.md) | How fast is RPF compared with WPF? |
