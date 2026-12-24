# Commands

[Docs](../README.md) > [Fundamentals](README.md) > Commands

**In one line:** a command is an object that stands for an action, such as Save.

A button or a key runs it, and it says whether it can run now. When it cannot run, the controls that use it become disabled.

For the actions of your app, put your own command on a view model. This is the usual practice in WPF today. Use the [built-in commands](#use-the-built-in-commands) for editing actions, such as Copy and Paste.

## Know the ICommand members

Every command implements `ICommand`:

| Member | Meaning |
| --- | --- |
| `Execute(parameter)` | Do the action. |
| `CanExecute(parameter)` | Say whether the action is allowed now. |
| `CanExecuteChanged` | Tell controls to ask `CanExecute` again. |

A button runs its `Command` when clicked. It passes `CommandParameter` to the command.

## Bind a button to your own command

Write a small command class:

```csharp
using System.Windows.Input;

public sealed class SaveCommand(Action save, Func<bool> canSave) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canSave();

    public void Execute(object? parameter) => save();

    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
```

Expose it as a property on your data and bind to it:

```xml
<Button Content="Save" Command="{Binding Save}" />
```

> [!WARNING]
> **Watch out: a button that stays disabled.** Call `Refresh` when the answer from `canSave` changes. If you do not, the button keeps its old state.

See [data binding](../data/data-binding.md).

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Button(["Button: Command"]):::view --> Command(["Your ICommand"]):::vm
    Key(["KeyBinding: Ctrl+S"]):::view --> Command
    Command -->|"Execute"| Code(["Your save code"]):::vm
    Command -.->|"CanExecute is false"| Disabled(["Button is disabled"]):::neutral
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Use the built-in commands

RPF has ready-made commands for common actions. They are routed commands. A routed command does no work itself. It sends a [routed event](routed-events.md) from a target element, and a `CommandBinding` further up handles it.

A button or menu item is its own target unless you set `CommandTarget`. A key binding starts from the focused element.

| Set | Examples |
| --- | --- |
| `ApplicationCommands` | `New`, `Open`, `Save`, `Copy`, `Paste`, `Undo` |
| `EditingCommands` | `ToggleBold`, `ToggleItalic` |
| `NavigationCommands` | `BrowseBack`, `Refresh` |
| `ComponentCommands` | `MoveDown`, `ScrollPageUp` |
| `MediaCommands` | `Play`, `Pause` |

Text boxes already handle the editing commands. Point the button at the box with `CommandTarget`.

```xml
<StackPanel>
    <Button x:Name="PasteButton" Content="Paste" Command="ApplicationCommands.Paste" />
    <TextBox x:Name="Editor" />
</StackPanel>
```

```csharp
PasteButton.CommandTarget = Editor;
```

> [!IMPORTANT]
> **Limit: set `CommandTarget` in menus and toolbars too.** WPF sends a command from a menu or toolbar on to the focused element. RPF does not do this yet.

## Handle a routed command

A `CommandBinding` links a command to the methods that carry it out.

```xml
<Window.CommandBindings>
    <CommandBinding Command="ApplicationCommands.Save"
                    Executed="OnSave"
                    CanExecute="OnCanSave" />
</Window.CommandBindings>
```

```csharp
private void OnSave(object sender, ExecutedRoutedEventArgs e) => SaveDocument();

private void OnCanSave(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = HasChanges;
```

`SaveDocument` and `HasChanges` are your own members.

## Add keyboard shortcuts

A key binding is a key press that runs a command. It is a [`KeyBinding`](../reference/system-windows-input.md) in code. Many built-in commands already have one: `Save` answers Ctrl+S.

```xml
<Window.InputBindings>
    <KeyBinding Key="F5" Command="NavigationCommands.Refresh" />
</Window.InputBindings>
```

> [!IMPORTANT]
> **Limit: create a bound `KeyBinding` in C#.** The portable XAML compiler does not accept `{Binding}` as its `Command` yet.

```csharp
InputBindings.Add(new KeyBinding(Save, Key.S, ModifierKeys.Control));
```

Here `Save` is a property that holds your command.

> [!IMPORTANT]
> **Limit: a `MouseBinding` does not run its command yet.** RPF checks input bindings for key presses only. Handle the mouse event and run the command there.

## Define your own routed command

Many WPF apps define routed commands for their own actions, and RPF supports that. In new code, use a command on a view model instead, as in [Bind a button to your own command](#bind-a-button-to-your-own-command). A routed command still helps when the focused element must decide who handles the action.

```csharp
public static class DocumentCommands
{
    public static readonly RoutedUICommand Export = new(
        "Export",
        nameof(Export),
        typeof(DocumentCommands),
        [new KeyGesture(Key.E, ModifierKeys.Control)]);
}
```

A `RoutedUICommand` is a routed command with display text. Menus show that text for you.

> [!NOTE]
> **Focus changes recheck routed commands.** The system asks them again after the keyboard focus moves. Call `CommandManager.InvalidateRequerySuggested()` when something else changes the answer.

## Watch commands reactively

This example updates a status bar when commands are asked again.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = CommandManager.ObserveRequerySuggested()
    .Subscribe(_ => UpdateStatusBar());

subscription.Dispose();
```

`ICommand` values have `ObserveCanExecuteChanged()`.

## Go deeper

### How routing works

[`RoutedCommand`](../reference/system-windows-input.md) raises [routed events](routed-events.md) from its target. The target is `CommandTarget`, or the focused element when you pass none.

| Step | Event | Direction |
| --- | --- | --- |
| Ask | `PreviewCanExecute`, then `CanExecute` | Down, then up |
| Run | `PreviewExecuted`, then `Executed` | Down, then up |

At each element, RPF checks the element's `CommandBindings`, then class bindings for its type and base types. A handled preview event stops the second event.

- A binding with `Executed` and no `CanExecute` handler answers `true`.
- A binding asks `CanExecute` again before it calls `Executed`.
- With no focused element and no target, `CanExecute` returns `false` and `Execute` does nothing.

### How key presses run commands

RPF handles `KeyDown` as it travels up. At each element it checks these in order.

1. The element's `InputBindings`, the last added first.
2. Class input bindings, the last added first.
3. The `InputGestures` of commands that have a `CommandBinding` there.

The first match ends the search. The event is marked handled, even when the command cannot run. A handler can set `ContinueRouting` to let the key travel on.

### How controls requery

`ButtonBase` and `MenuItem` subscribe to `CanExecuteChanged`. They ask again when `Command`, `CommandParameter` or `CommandTarget` changes. A `false` answer disables the control through `IsEnabledCore`.

A control holds its command subscription without keeping itself alive. You may raise `CanExecuteChanged` on a background thread. The control then asks on its UI thread.

`RequerySuggested` belongs to one thread. Calls to `InvalidateRequerySuggested` combine into one notification at `Background` priority. A routed command's `CanExecuteChanged` is this event.

RPF requeries when the keyboard focus moves. Some controls also requery, such as text boxes, `DataGrid` and the document viewers.

> [!WARNING]
> **Watch out: `RequerySuggested` holds handlers weakly.** When you subscribe to the event directly, keep your delegate in a field. Otherwise the handler can stop running.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentException` or `ArgumentNullException` | A routed command gets an empty name. |
| `ArgumentNullException` | A routed command gets no owner type. |
| `InvalidOperationException` | A command target is not a `UIElement` or `ContentElement`. |
| `NotSupportedException` | A `KeyGesture` uses a letter or digit without Control, Alt or Windows. |
| `ArgumentException` | A `MouseBinding` gets a gesture that is not a `MouseGesture`. |

### Performance

`CanExecute` runs on the UI thread each time a control asks. Keep it quick, and do not read files or call services there.

### Extend or replace it

- `CommandManager.RegisterClassCommandBinding` adds a binding for every instance of a type.
- `CommandManager.RegisterClassInputBinding` adds a key binding for a type. It freezes the binding.
- `CommandManager.AddExecutedHandler` and `AddCanExecuteHandler` attach handlers without a binding.
- Your own control can implement `ICommandSource`. It must call the command itself, as `ButtonBase` does.

### Differences from WPF

- A `MouseBinding` never runs its command.
- A menu or toolbar does not redirect a command to the focused element.
- RPF does not requery after each key or mouse button release.

### Source

- `src/RPF.PresentationCore/CommandManager.cs`
- `src/RPF.PresentationCore/RoutedCommand.cs`
- `src/RPF.PresentationCore/CommandBinding.cs`
- `src/RPF.PresentationFramework/ButtonBase.Commands.cs`

## See also

- [Routed events](routed-events.md)
- [Focus and keyboard navigation](focus-and-keyboard-navigation.md)
- [Menu control](../controls/menu.md)
