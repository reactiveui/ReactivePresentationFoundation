# Accessibility

[Docs](../README.md) > [Platforms](README.md) > Accessibility

**In one line:** accessibility lets people use your app with tools such as screen readers.

A **screen reader** is a program that reads the screen aloud, for people who cannot see it well. It cannot work from pixels, so your app has to describe itself. **UI Automation** is how it does that: a tree of items saying what each control is, what it is called and what it can do.

Built-in controls describe themselves already, and RPF keeps WPF's API for adding what they cannot guess.

## Name your controls

The word "Save" on a button already makes a good name. An "X", or an empty text box, tells the listener nothing. `AutomationProperties` lets you say what it is for.

```xml
<StackPanel>
  <Label x:Name="SearchLabel" Content="Search notes" />
  <TextBox x:Name="SearchBox" />
  <Button x:Name="DeleteButton" Content="X" />
</StackPanel>
```

> [!IMPORTANT]
> **Limit: set `AutomationProperties` in C#.** The portable XAML compiler does not accept them yet.

```csharp
using System.Windows.Automation;

AutomationProperties.SetLabeledBy(SearchBox, SearchLabel);
AutomationProperties.SetHelpText(SearchBox, "Type a word, then press Enter.");
AutomationProperties.SetName(DeleteButton, "Delete note");
```

| Property | Use it for |
| --- | --- |
| `AutomationProperties.Name` | The name read aloud. |
| `AutomationProperties.LabeledBy` | Point to the element whose text names this one. |
| `AutomationProperties.HelpText` | A longer hint. |
| `AutomationProperties.AutomationId` | A stable name for automated tests. |

## Announce a change

A sighted user sees "Note saved" appear, but a screen reader may say nothing about it. Raise a notification to have the message read aloud. Here `StatusText` is the `TextBlock` that shows the message.

```csharp
using System.Windows.Automation;
using System.Windows.Automation.Peers;

var peer = UIElementAutomationPeer.CreatePeerForElement(StatusText);
peer?.RaiseNotificationEvent(
    AutomationNotificationKind.ActionCompleted,
    AutomationNotificationProcessing.ImportantMostRecent,
    "Note saved",
    "note-saved");
```

The first text is what the user hears. The second, `note-saved`, is a short name you choose to identify this kind of message.

## Describe a custom control

Each control is described to UI Automation by a companion object, called its **automation peer**. Built-in controls come with one. When you write your own control, give it a peer too, or screen readers will not know what it is.

```csharp
using System.Windows.Automation.Peers;

public sealed class RatingStars : Control
{
    protected override AutomationPeer OnCreateAutomationPeer() => new RatingStarsAutomationPeer(this);
}

public sealed class RatingStarsAutomationPeer(RatingStars owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore() => nameof(RatingStars);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
}
```

That peer tells a tool what the control is, but not yet how to use it. A **pattern** is a standard way for a tool to operate a control. The Invoke pattern presses a button, and the RangeValue pattern reads and sets a number.

To let a tool change the star rating, implement `IRangeValueProvider` on your peer. Then return the peer from `GetPattern` when the RangeValue pattern is asked for.

## How screen readers reach your app

| System | How the peer tree reaches tools | What you do |
| --- | --- | --- |
| Windows, `WindowsWpf` | Microsoft's UI Automation. | Nothing extra. |
| Windows, portable backend | RPF's UI Automation bridge. | Nothing extra. |
| macOS | NSAccessibility, used by VoiceOver. | Nothing extra. |
| Linux | AT-SPI, the Linux accessibility service. | Turn it on and start it. |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    WinReader(["Screen reader on Windows"]):::neutral
    LinuxReader(["Screen reader on Linux"]):::neutral
    Uia(["UI Automation"]):::model
    AtSpi(["AT-SPI"]):::model
    UiaBridge(["RPF UI Automation bridge"]):::model
    AtSpiBridge(["RPF AT-SPI bridge"]):::model
    Peer(["Automation peer"]):::vm
    Control(["Your control"]):::view
    WinReader --> Uia --> UiaBridge --> Peer
    LinuxReader --> AtSpi --> AtSpiBridge --> Peer
    Peer --> Control
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Turn on Linux screen reader support

1. Add these properties to your project. This brings in `RPF.Linux.AtSpi`, `RPF.Accessibility` and `RPF.Linux.DBus`.

   ```xml
   <PropertyGroup>
     <RPFBackend>Portable</RPFBackend>
     <RPFEnableLinuxAtSpi>true</RPFEnableLinuxAtSpi>
   </PropertyGroup>
   ```

2. Start the watcher from your application.

> [!WARNING]
> **Watch out: the property alone starts nothing.** Your code must start the watcher or the bridge.

The watcher waits for a screen reader to be switched on. It then starts the bridge, and stops it again when the screen reader is switched off.

```csharp
using RPF.Linux.AtSpi;

public partial class App : Application
{
    private AtSpiBridgeWatcher? _watcher;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (OperatingSystem.IsLinux())
        {
            _watcher = await AtSpiBridgeWatcher.WatchAsync(this, new AtSpiBridgeOptions(), CancellationToken.None);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        if (_watcher is not null)
        {
            await _watcher.DisposeAsync();
        }
    }
}
```

`WatchAsync` can return `null`, for example when there is no bus to connect to.

To serve the app all the time, call `AtSpiBridge.StartAsync` with the same arguments. It returns `null` when the accessibility bus is not available. Dispose the bridge when you are done.

With `WindowsWpf`, `RPFEnableLinuxAtSpi` is error `RPF0010`.

## Read another part of your UI from code

The UI Automation client API (`RPF.UIAutomationClient`, namespace `System.Windows.Automation`) reads the tree. It is an older .NET API that most apps never need.

> [!TIP]
> **Test logic through view models.** Use this API only when a test must drive the UI itself.

> [!IMPORTANT]
> **Limit: your own process only.** On the portable backend, the client cannot inspect other programs.

```csharp
var condition = new PropertyCondition(AutomationElement.NameProperty, "Delete note");
var found = AutomationElement.RootElement.FindFirst(TreeScope.Descendants, condition);
if (found is not null && found.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern))
{
    ((InvokePattern)pattern).Invoke();
}
```

## Observe names reactively

This example observes the accessible name of a button. See [RPF reactive features](../reactive/README.md).

```csharp
using ReactiveUI.Primitives;

IDisposable names = AutomationProperties.ObserveName(DeleteButton)
    .Subscribe(static name => Console.WriteLine(name));
Closed += (_, _) => names.Dispose();
```

## Limits

- Screen reader support off Windows is newer and covers less than on Windows. Test with a real screen reader.
- On macOS, tables are reported as rows without column or cell details.

## Go deeper

### How it works

A peer is made only when something asks for it. `UIElementAutomationPeer.CreatePeerForElement` calls `OnCreateAutomationPeer` and the element keeps the result. `FromElement` returns the cached peer, or `null`, and creates nothing.

The Linux bridge and the macOS bridge do not read your controls directly. They keep a mirror of the peer tree (`RPF.Accessibility`, class `TreeMirror`).

1. A peer reports a change: a property, an event, or `InvalidatePeer`.
2. The mirror marks that node and queues one refresh at `DispatcherPriority.Background`.
3. The refresh reads the peer on the UI thread and updates the node, its children or its whole subtree.
4. Screen reader requests are answered from the mirror.

The Windows portable bridge (`UiaBridge`) answers UI Automation requests from Windows instead. The type reference is in [System.Windows.Automation](../reference/system-windows-automation.md) and [automation peers](../reference/system-windows-automation-peers.md).

### Every option

Where a peer gets its text when you set nothing:

| Value | Order RPF checks |
| --- | --- |
| Name | `AutomationProperties.Name`, then the name of the `LabeledBy` element, then an empty string. Some built-in peers add their own content. |
| Automation ID | `AutomationProperties.AutomationId`, then `Uid`, then the element's `Name`. |
| Help text | `AutomationProperties.HelpText`, then the tooltip text. |

`AutomationProperties` has 18 attached properties. The ones not shown above include `ItemType`, `ItemStatus`, `HeadingLevel`, `PositionInSet`, `SizeOfSet`, `IsDialog`, `IsRequiredForForm`, `LiveSetting`, `AccessKey` and `AcceleratorKey`.

`AtSpiBridgeOptions` sets up the Linux bridge:

| Property | Default | Effect |
| --- | --- | --- |
| `ApplicationName` | The entry assembly name, or `RPF`. | The name of the application in the tree. |
| `OriginX`, `OriginY` | 0 | Screen position of the window origin. Wayland does not report it, so screen coordinates equal window coordinates. |
| `BusAddress` | `null` | The accessibility bus. When `null`, RPF asks the session bus. |

`AtSpiBridge.IsAssistiveTechnologyEnabledAsync` tells you whether the desktop's screen reader switch is on.

### Exceptions and edge cases

| Call | Result |
| --- | --- |
| `AtSpiBridge.StartAsync` or `WatchAsync` with a `null` application | `ArgumentNullException`. |
| `StartAsync` when no accessibility bus address is found | Returns `null`. |
| `StartAsync` when the registry does not answer in 5 seconds | `TimeoutException`. |
| `WatchAsync` when the session has no bus | Returns `null`. |
| `RaiseNotificationEvent` on Windows with no client listening | Does nothing. |

### Threading

Create peers and raise events on the UI thread. An invalidation that arrives from another thread is moved to the UI thread. The bridges read your peers on the UI thread only.

### Performance

The watcher costs a session bus connection and one signal subscription while no screen reader is on. It builds no mirror then. Changes are batched into background refreshes, so a burst of property changes does not run one read each.

### Extend or replace it

Override the `...Core` methods of your peer, such as `GetNameCore`, `GetClassNameCore` and `GetPattern`. Call `InvalidatePeer` or `ResetChildrenCache` when the children you report change.

### Differences from WPF

- On `Portable`, the UI Automation client reads your own process only.
- macOS reports a table as rows, without columns or cells.
- On Wayland, screen coordinates are window coordinates unless you set `OriginX` and `OriginY`.

### Source

- `src/RPF.PresentationCore/Automation/Peers/`
- `src/RPF.PresentationCore/Automation/AutomationProperties.cs`
- `src/RPF.Accessibility/Mirror/TreeMirror.cs`
- `src/RPF.Linux.AtSpi/AtSpiBridge.cs` and `AtSpiBridgeWatcher.cs`
- `src/RPF.Platform/Platforms/windows/Automation/UiaBridge.cs`
- `src/RPF.Platform/Platforms/macos/MacAccessibilityBridge.cs`

## See also

- [Linux](linux.md)
- [macOS](macos.md)
- [Controls](../controls/README.md)
