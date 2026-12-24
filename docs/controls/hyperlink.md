# Hyperlink

[Docs](../README.md) > [Controls](README.md) > Hyperlink

**In one line:** a `Hyperlink` is clickable text, like a link on a web page.

A `Hyperlink` is not a control on its own. It goes inside text, such as a [TextBlock](text-block.md) or a [flow document](../documents/README.md). It is in the `System.Windows.Documents` namespace.

## Open a web page

```xml
<TextBlock>
    Read the
    <Hyperlink x:Name="SiteLink" NavigateUri="https://example.com">project site</Hyperlink>.
</TextBlock>
```

> [!WARNING]
> **Watch out: clicking opens nothing.** A `Hyperlink` in a window does not open a browser by itself. It raises `RequestNavigate`, so handle that event.

> [!IMPORTANT]
> **Limit: subscribe to `RequestNavigate` in C#.** The portable XAML compiler does not accept the event yet.

```csharp
using System.Diagnostics;
using System.Windows.Navigation;

public MainWindow()
{
    InitializeComponent();
    SiteLink.RequestNavigate += OnOpenLink;
}

private static void OnOpenLink(object sender, RequestNavigateEventArgs e)
{
    Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
    e.Handled = true;
}
```

> [!NOTE]
> **Only open addresses you trust.** Check that the address starts with `https` when it came from a user or a file.

> [!WARNING]
> **Watch out: links in a `RichTextBox`.** Inside a [RichTextBox](rich-text-box.md), links respond only when `IsDocumentEnabled` is `true`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    click(["The user clicks the link"]):::neutral
    uri{"Is NavigateUri set?"}:::neutral
    request(["RequestNavigate is raised"]):::view
    handled{"Did a handler set<br/>e.Handled?"}:::neutral
    frame{"Is the link inside a Frame<br/>or NavigationWindow?"}:::neutral
    open(["The frame opens the address"]):::neutral
    done(["Click is raised, then Command runs"]):::neutral
    click --> uri
    uri -->|"yes"| request
    uri -->|"no"| done
    request --> handled
    handled -->|"yes"| done
    handled -->|"no"| frame
    frame -->|"yes"| open
    frame -->|"no: nothing opens"| done
    open --> done
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Run code instead

Handle `Click`, or set a [command](../fundamentals/commands.md).

```xml
<StackPanel>
    <TextBlock>
        <Hyperlink Click="OnShowHelp">Show help</Hyperlink>
    </TextBlock>
    <TextBlock>
        <Hyperlink Command="{Binding RefreshCommand}">Refresh</Hyperlink>
    </TextBlock>
</StackPanel>
```

```csharp
private void OnShowHelp(object sender, RoutedEventArgs e) => MessageBox.Show("Help text");
```

## Move between pages

Inside a [Frame](frame-and-page.md), `NavigateUri` can name another page, and the frame loads it without extra code. This page style of navigation is less common in new WPF apps. Many swap the view model and let a data template draw it. See [navigation](../fundamentals/navigation.md).

## Members you use most

| Member | What it does |
| --- | --- |
| `NavigateUri` | The address the link points to. |
| `TargetName` | The frame to open the address in. |
| `Click` | Raised when the user clicks. |
| `RequestNavigate` | Raised when the link asks to open `NavigateUri`. |
| `Command`, `CommandParameter` | A command to run and the value to pass it. |
| `DoClick()` | Click the link from code. |

`RequestNavigate` is a routed event. So one handler on the window can open every link.

## Observe the link reactively

This example shows the address of each requested link in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Documents;

IDisposable requests = SiteLink.ObserveRequestNavigate()
    .Subscribe(e => Title = e.Uri.AbsoluteUri);
Closed += (_, _) => requests.Dispose();
```

`ObserveClick()` and `ObserveNavigateUri()` work the same way.

## Go deeper

Type row: [`Hyperlink` in the reference](../reference/system-windows-documents.md).

### How it works

`Hyperlink` is a `Span`, so it is text content and not a `FrameworkElement`. A mouse press gives it focus and captures the mouse. A release over the link calls `OnClick()`. A release elsewhere cancels the click. Pressing Enter on a focused link also calls `OnClick()`. Space does not.

`OnClick()` runs these steps in order:

1. It raises the automation invoke event, if a client listens.
2. It raises `RequestNavigate`, if `NavigateUri` is set.
3. If no handler marked it handled, the nearest navigation service opens the address. Outside a `Frame` or `NavigationWindow`, nothing happens.
4. It raises `Click`.
5. It runs `Command`.

A `RoutedCommand` runs on `CommandTarget`, or on the link when `CommandTarget` is `null`.

The automation peer reports the control type `Hyperlink` and supports the invoke pattern. The name is `AutomationProperties.Name` when set, and otherwise the link text.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `NavigateUri` | `Uri` | `null` | The address for `RequestNavigate`. |
| `TargetName` | `string` | Empty | Arrives as `RequestNavigateEventArgs.Target`. |
| `Command` | `ICommand` | `null` | Runs after `Click`. |
| `CommandParameter` | `object` | `null` | Passed to the command. |
| `CommandTarget` | `IInputElement` | `null` | Target of a `RoutedCommand`. |
| `Focusable` | `bool` | `true` | `Hyperlink` changes the inherited default. |

The protected `BaseUri` property and the protected virtual `OnClick()` method are there for subclasses.

The Aero2 theme underlines the link and uses the system hot-track color. It turns the text red under the pointer, except in high contrast. A disabled link turns gray. An enabled link shows the hand cursor.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A link is added inside another link | `InvalidOperationException`. |
| `Command` cannot run | The link is disabled. |
| `DoClick()` on a disabled link | It still raises `RequestNavigate` and `Click`. |
| `NavigateUri` is `null` | No `RequestNavigate`. `Click` and `Command` still run. |
| UI Automation invokes a disabled link | `ElementNotEnabledException`. |

In an editable `RichTextBox`, a plain click places the caret. Hold Ctrl to follow the link.

### Source

- `src/RPF.PresentationFramework/Documents/Hyperlink.cs`
- `src/RPF.PresentationFramework/Documents/Hyperlink.Command.cs`
- `src/RPF.PresentationFramework/Documents/Hyperlink.Navigation.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/HyperlinkStyles.cs`

## See also

- [TextBlock](text-block.md)
- [Button](button.md)
