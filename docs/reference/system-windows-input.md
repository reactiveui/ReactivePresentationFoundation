# System.Windows.Input

[Docs](../README.md) > [API reference](README.md) > System.Windows.Input

`System.Windows.Input` holds the types for keyboard, mouse, touch and pen input, and for commands. Start with [Input](../fundamentals/input.md), [Commands](../fundamentals/commands.md) and [Focus and keyboard navigation](../fundamentals/focus-and-keyboard-navigation.md). Pen and finger features are taught in [Touch, stylus and manipulation](../platform/touch-stylus-and-manipulation.md).

This page lists the types in the `PresentationCore` library. Some related types, such as `Key`, `ModifierKeys` and `ICommand`, are defined in other libraries under the same namespace. [Member conventions](member-conventions.md) explains shared member patterns.

An **event args** class is the object that carries the details of one event. Each event args class has a matching delegate type, which is the shape of the method that handles the event.

## Commands

For actions of your app, write your own `ICommand` on a view model. The types below are for routed commands, which send a routed event from the focused element.

### Ready-made command sets

Each class below has static properties that return a `RoutedUICommand`. A routed command does nothing until a `CommandBinding` or a control handles it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ApplicationCommands` | class | Holds commands that most apps share. | `New`, `Open`, `Save`, `SaveAs`, `Copy`, `Cut`, `Paste`, `Undo`, `Redo`, `Delete`, `Find`, `Replace`, `SelectAll`, `Print`, `PrintPreview`, `CancelPrint`, `Close`, `Properties`, `CorrectionList`, `NotACommand` (does nothing, used to block a shortcut) |
| `ComponentCommands` | class | Holds commands that move or select inside a control. | `MoveDown`, `MoveToEnd`, `ScrollPageDown`, `SelectToHome` |
| `MediaCommands` | class | Holds commands for playing sound and video. | `Play`, `Pause`, `Stop`, `NextTrack`, `IncreaseVolume` |
| `NavigationCommands` | class | Holds commands for moving between pages and zooming. | `BrowseBack`, `BrowseForward`, `Refresh`, `NextPage`, `IncreaseZoom` |

<details>
<summary><code>ComponentCommands</code> members</summary>

Each shortcut below is the default. "None" means you add your own gesture.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MoveUp`, `MoveDown`, `MoveLeft`, `MoveRight` | property | `RoutedUICommand` | Moves in that direction. Default: the matching arrow key. |
| `MoveToHome`, `MoveToEnd` | property | `RoutedUICommand` | Moves to the start or end. Default: Home, End. |
| `MoveToPageUp`, `MoveToPageDown` | property | `RoutedUICommand` | Moves one page. Default: PageUp, PageDown. |
| `ExtendSelectionUp`, `ExtendSelectionDown`, `ExtendSelectionLeft`, `ExtendSelectionRight` | property | `RoutedUICommand` | Grows the selection. Default: Shift with the arrow key. |
| `SelectToHome`, `SelectToEnd` | property | `RoutedUICommand` | Selects to the start or end. Default: Shift+Home, Shift+End. |
| `SelectToPageUp`, `SelectToPageDown` | property | `RoutedUICommand` | Selects one page. Default: Shift+PageUp, Shift+PageDown. |
| `MoveFocusForward`, `MoveFocusBack` | property | `RoutedUICommand` | Moves focus to the next or previous element. Default: Tab, Shift+Tab. |
| `MoveFocusUp`, `MoveFocusDown`, `MoveFocusPageUp`, `MoveFocusPageDown` | property | `RoutedUICommand` | Moves focus without changing the selection. Default: none. |
| `ScrollByLine`, `ScrollPageUp`, `ScrollPageDown`, `ScrollPageLeft`, `ScrollPageRight` | property | `RoutedUICommand` | Scrolls by a line or a page. Default: none. |

</details>

<details>
<summary><code>MediaCommands</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Play`, `Pause`, `Record`, `FastForward`, `Rewind`, `Select` | property | `RoutedUICommand` | Player actions. Default: none. |
| `Stop`, `TogglePlayPause` | property | `RoutedUICommand` | Stops, or switches between play and pause. Default: the media keys. |
| `NextTrack`, `PreviousTrack` | property | `RoutedUICommand` | Changes track. Default: the media keys. |
| `IncreaseVolume`, `DecreaseVolume`, `MuteVolume` | property | `RoutedUICommand` | Changes the volume. Default: the volume keys. |
| `ChannelUp`, `ChannelDown` | property | `RoutedUICommand` | Changes channel. Default: none. |
| `BoostBass`, `IncreaseBass`, `DecreaseBass`, `IncreaseTreble`, `DecreaseTreble` | property | `RoutedUICommand` | Changes the tone. Default: none. |
| `IncreaseMicrophoneVolume`, `DecreaseMicrophoneVolume`, `MuteMicrophoneVolume`, `ToggleMicrophoneOnOff` | property | `RoutedUICommand` | Controls the microphone. Default: none. |

</details>

<details>
<summary><code>NavigationCommands</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BrowseBack`, `BrowseForward` | property | `RoutedUICommand` | Goes back or forward. Default: Alt+Left, Alt+Right and the browser keys. |
| `BrowseHome` | property | `RoutedUICommand` | Goes to the home page. Default: Alt+Home and the browser key. |
| `BrowseStop` | property | `RoutedUICommand` | Stops loading. Default: the browser stop key. |
| `Refresh` | property | `RoutedUICommand` | Reloads. Default: F5 and the browser key. |
| `Search` | property | `RoutedUICommand` | Searches. Default: Ctrl+E and the browser key. |
| `Favorites` | property | `RoutedUICommand` | Opens saved places. Default: Ctrl+I and the browser key. |
| `FirstPage`, `LastPage` | property | `RoutedUICommand` | Jumps to the first or last page. Default: Ctrl+Home, Ctrl+End. |
| `PreviousPage`, `NextPage` | property | `RoutedUICommand` | Moves one page. Default: Ctrl+PageUp, Ctrl+PageDown. |
| `GoToPage` | property | `RoutedUICommand` | Asks for a page number. Default: Ctrl+G. |
| `IncreaseZoom`, `DecreaseZoom` | property | `RoutedUICommand` | Zooms in or out. Default: Ctrl with plus or minus. |
| `Zoom` | property | `RoutedUICommand` | Sets a zoom level. Default: none. |
| `NavigateJournal` | property | `RoutedUICommand` | Goes to an entry in the navigation history. Default: none. |

</details>

### Routed command types

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RoutedCommand` | class | A command that sends routed events to find the code that runs it. | `Execute`, `CanExecute`, `Name`, `InputGestures`, `OwnerType` (the type that declares it) |
| `RoutedUICommand` | class | A routed command that also has text for menus. | `Text` |
| `CommandBinding` | class | Links a command to the methods that run it. | `Command`, `Executed`, `CanExecute`, `PreviewExecuted` and `PreviewCanExecute` (run on the way down) |
| `CommandBindingCollection` | class | The list of command bindings on an element. | `Add`, `Remove`, `Count`, `AddRange` (adds every item of a list) |
| `CommandManager` | class | Connects routed commands to elements and asks them again when things change. | `InvalidateRequerySuggested`, `RequerySuggested`, `RegisterClassCommandBinding` |
| `ICommandSource` | interface | Implemented by things that run a command, such as buttons. | `Command`, `CommandParameter`, `CommandTarget` |
| `CanExecuteChangedEventManager` | class | Subscribes to `CanExecuteChanged` without keeping the listener alive. | `AddHandler`, `RemoveHandler` |

<details>
<summary><code>CommandManager</code> members</summary>

The handler methods take an element. `ArgumentNullException` is thrown when a registration argument is `null`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `InvalidateRequerySuggested` | method | `void InvalidateRequerySuggested()` | Asks every command to check again whether it can run. |
| `RequerySuggested` | event | `EventHandler?` | Raised when commands should check again. |
| `RegisterClassCommandBinding` | method | `void RegisterClassCommandBinding(Type type, CommandBinding commandBinding)` | Adds a command binding for every object of a class. |
| `RegisterClassInputBinding` | method | `void RegisterClassInputBinding(Type type, InputBinding inputBinding)` | Adds a shortcut for every object of a class. |
| `ExecutedEvent`, `AddExecutedHandler`, `RemoveExecutedHandler` | field and methods | `RoutedEvent`, `void Add(UIElement element, ExecutedRoutedEventHandler handler)` | A command is running. |
| `PreviewExecutedEvent`, `AddPreviewExecutedHandler`, `RemovePreviewExecutedHandler` | field and methods | `RoutedEvent`, `void Add(UIElement element, ExecutedRoutedEventHandler handler)` | The same, on the way down. |
| `CanExecuteEvent`, `AddCanExecuteHandler`, `RemoveCanExecuteHandler` | field and methods | `RoutedEvent`, `void Add(UIElement element, CanExecuteRoutedEventHandler handler)` | A command asks if it can run. |
| `PreviewCanExecuteEvent`, `AddPreviewCanExecuteHandler`, `RemovePreviewCanExecuteHandler` | field and methods | `RoutedEvent`, `void Add(UIElement element, CanExecuteRoutedEventHandler handler)` | The same, on the way down. |

</details>

<details>
<summary>Routed command and binding list members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RoutedCommand` | constructor | `RoutedCommand(string name, Type ownerType)` | The `RoutedCommand` constructor throws `ArgumentException` for an empty name. |
| `Execute`, `CanExecute` | method | `void Execute(object? parameter, IInputElement? target)`, `bool CanExecute(object? parameter, IInputElement? target)` | `Execute` and `CanExecute` throw `InvalidOperationException` for a target that is not a `UIElement` or `ContentElement`. |
| `CommandBindingCollection` | constructor | `CommandBindingCollection(IList? commandBindings)` | The `CommandBindingCollection` constructor throws `NotSupportedException` for an item that is not a command binding. |
| `Add`, `AddRange`, `Insert` | method | `int Add(CommandBinding commandBinding)`, `void AddRange(ICollection collection)`, `void Insert(int index, CommandBinding commandBinding)` | On `CommandBindingCollection`, `Add`, `AddRange` and `Insert` throw `NotSupportedException` for `null` or another kind of item. |

</details>

### Command event args

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ExecutedRoutedEventArgs` | class | Carries the command that is running. | `Command`, `Parameter` |
| `ExecutedRoutedEventHandler` | delegate | Handles `Executed`. | Takes the sender and `ExecutedRoutedEventArgs`. |
| `CanExecuteRoutedEventArgs` | class | Lets your code say if a command may run now. | `CanExecute`, `Command`, `Parameter`, `ContinueRouting` |
| `CanExecuteRoutedEventHandler` | delegate | Handles `CanExecute`. | Takes the sender and `CanExecuteRoutedEventArgs`. |

## Shortcuts and gestures

A **gesture** is a key press or mouse click that means "do this". An **input binding** links a gesture to a command.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InputBinding` | class | Links any gesture to a command. | `Command`, `CommandParameter`, `Gesture` |
| `KeyBinding` | class | Runs a command when a key is pressed. | `Key`, `Modifiers`, `Command` |
| `MouseBinding` | class | Runs a command on a mouse action. | `MouseAction`, `Command` |
| `InputBindingCollection` | class | The list of input bindings on an element. | `Add`, `Remove`, `Count`, `AddRange` (adds every item of a list) |
| `InputGesture` | abstract class | The base class for gestures. | `Matches` |
| `KeyGesture` | class | A key together with modifier keys such as Ctrl. | `Key`, `Modifiers`, `DisplayString`, `GetDisplayStringForCulture` (the shortcut text for a language) |
| `MouseGesture` | class | A mouse action together with modifier keys. | `MouseAction`, `Modifiers` |
| `InputGestureCollection` | class | The default gestures of a command. | `Add`, `Remove`, `Seal`, `AddRange` (adds every item of a list) |
| `MouseAction` | enum | Names the kind of click or wheel move. | Values: `None`, `LeftClick`, `RightClick`, `MiddleClick`, `WheelClick`, `LeftDoubleClick`, `RightDoubleClick`, `MiddleDoubleClick` |

<details>
<summary>Input binding and gesture members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CommandParameter`, `CommandTarget` | property | `object`, `IInputElement` | What an `InputBinding` passes to its command. The default of `CommandParameter` and `CommandTarget` is `null`. |
| `Command` | property | `ICommand` | The command that an `InputBinding` runs. The default is `null`. |
| `Key` | property | `Key` | The key of a `KeyBinding`. The default is `None`. |
| `Modifiers` | property | `ModifierKeys` | The modifier keys of a `KeyBinding`. The default is `None`. |
| `MouseAction` | property | `MouseAction` | The mouse action of a `MouseBinding`. The default is `None`. On `MouseGesture`, `MouseAction` throws `InvalidEnumArgumentException` when set to an undefined value. |
| `KeyGesture` | constructor | `KeyGesture(Key key, ModifierKeys modifiers)` | The `KeyGesture` constructor throws `InvalidEnumArgumentException` for an undefined key or modifier. |
| `InputBindingCollection` | constructor | `InputBindingCollection(IList? inputBindings)` | The `InputBindingCollection` constructor throws `NotSupportedException` for an item that is not an input binding. |
| `Add`, `AddRange`, `Insert` | method | `int Add(InputBinding inputBinding)`, `void AddRange(ICollection collection)`, `void Insert(int index, InputBinding inputBinding)` | On `InputBindingCollection`, `Add`, `AddRange` and `Insert` throw `NotSupportedException` for `null` or another kind of item. |
| `InputGestureCollection` | constructor | `InputGestureCollection(IList? inputGestures)` | The `InputGestureCollection` constructor throws `NotSupportedException` for an item that is not a gesture. |
| `Add`, `AddRange`, `Insert` | method | `int Add(InputGesture inputGesture)`, `void AddRange(ICollection collection)`, `void Insert(int index, InputGesture inputGesture)` | On `InputGestureCollection`, `Add`, `AddRange` and `Insert` throw `NotSupportedException` after `Seal`, or for another kind of item. |
| `Clear`, `Remove`, `RemoveAt` | method | `void Clear()`, `void Remove(InputGesture inputGesture)`, `void RemoveAt(int index)` | On `InputGestureCollection`, `Clear`, `Remove` and `RemoveAt` throw `NotSupportedException` after `Seal`. |

</details>

> [!WARNING]
> **Watch out: letter keys need a modifier.** A `KeyGesture` for a plain letter or digit throws an error. Add Ctrl or Alt, or handle `KeyDown` instead.

## Access keys

See [access keys](../fundamentals/focus-and-keyboard-navigation.md#add-access-keys).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AccessKeyManager` | class | Registers access keys and presses them from code. | `Register`, `Unregister`, `ProcessKey`, `IsKeyRegistered`, `AccessKeyPressedEvent`, `AddAccessKeyPressedHandler`, `RemoveAccessKeyPressedHandler` |
| `AccessKeyEventArgs` | class | Tells a control that its access key was pressed. | `Key`, `IsMultiple` |
| `AccessKeyPressedEventArgs` | class | Lets an element choose who answers a key. | `Key`, `Scope`, `Target` |
| `AccessKeyPressedEventHandler` | delegate | Handles the access key pressed event. | Takes the sender and `AccessKeyPressedEventArgs`. |

<details>
<summary><code>AccessKeyManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Unregister`, `ProcessKey`, `IsKeyRegistered` | method | `void Unregister(string key, IInputElement element)`, `bool ProcessKey(object scope, string key, bool isMultiple)`, `bool IsKeyRegistered(object scope, string key)` | `Unregister`, `ProcessKey` and `IsKeyRegistered` throw `ArgumentException` for a key that is more than one character. |
| `AddAccessKeyPressedHandler`, `RemoveAccessKeyPressedHandler` | method | `void Add(DependencyObject element, AccessKeyPressedEventHandler handler)` | `AddAccessKeyPressedHandler` and `RemoveAccessKeyPressedHandler` throw `ArgumentException` when the element is not an input element. |

</details>

## Keyboard and focus

Use the static `Keyboard` class to read key state and to move focus.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Keyboard` | class | Reads the keyboard and the focused element. | `IsKeyDown`, `Modifiers`, `FocusedElement`, `Focus`, `ClearFocus` |
| `KeyboardDevice` | abstract class | The keyboard behind the `Keyboard` class. | `IsKeyToggled`, `GetKeyStates`, `FocusedElement`, `IsKeyUp`, `DefaultRestoreFocusMode`, `GetKeyStatesFromSystem` (the protected method that reads the real keyboard) |
| `FocusManager` | class | Keeps a remembered focus for each focus scope, such as a window or menu. | `GetFocusedElement`, `SetIsFocusScope`, `GetFocusScope` |
| `KeyStates` | enum | Says if a key is up, held down or toggled on. | Values: `None`, `Down`, `Toggled` |
| `RestoreFocusMode` | enum | Says if focus returns automatically after a window is used again. | Values: `Auto`, `None` |

<details>
<summary><code>Keyboard</code> members</summary>

The handler methods take an element and a delegate.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PrimaryDevice` | property | `KeyboardDevice` | The keyboard device. |
| `FocusedElement` | property | `IInputElement` | The element that has keyboard focus, or `null`. |
| `Modifiers` | property | `ModifierKeys` | Which of Ctrl, Alt, Shift and the system key are down. |
| `DefaultRestoreFocusMode` | property | `RestoreFocusMode` | Says if focus returns when a window is used again. Default: `Auto`. |
| `Focus` | method | `IInputElement Focus(IInputElement element)` | Moves focus to an element and returns the focused element. Throws `ArgumentException` for an object that cannot take focus. Throws `InvalidOperationException` when the parents of the element form a loop. |
| `ClearFocus` | method | `void ClearFocus()` | Removes keyboard focus. |
| `IsKeyDown`, `IsKeyUp`, `IsKeyToggled`, `GetKeyStates` | method | `bool IsKeyDown(Key key)`, `bool IsKeyUp(Key key)`, `bool IsKeyToggled(Key key)`, `KeyStates GetKeyStates(Key key)` | Reads the state of one key. |
| `KeyDownEvent`, `AddKeyDownHandler`, `RemoveKeyDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyEventHandler handler)` | A key was pressed. Throws `ArgumentException` when the element is not an input element. |
| `PreviewKeyDownEvent`, `AddPreviewKeyDownHandler`, `RemovePreviewKeyDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `KeyUpEvent`, `AddKeyUpHandler`, `RemoveKeyUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyEventHandler handler)` | A key was let go. Throws `ArgumentException` when the element is not an input element. |
| `PreviewKeyUpEvent`, `AddPreviewKeyUpHandler`, `RemovePreviewKeyUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `GotKeyboardFocusEvent`, `AddGotKeyboardFocusHandler`, `RemoveGotKeyboardFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyboardFocusChangedEventHandler handler)` | An element received focus. Throws `ArgumentException` when the element is not an input element. |
| `PreviewGotKeyboardFocusEvent`, `AddPreviewGotKeyboardFocusHandler`, `RemovePreviewGotKeyboardFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyboardFocusChangedEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `LostKeyboardFocusEvent`, `AddLostKeyboardFocusHandler`, `RemoveLostKeyboardFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyboardFocusChangedEventHandler handler)` | An element lost focus. Throws `ArgumentException` when the element is not an input element. |
| `PreviewLostKeyboardFocusEvent`, `AddPreviewLostKeyboardFocusHandler`, `RemovePreviewLostKeyboardFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyboardFocusChangedEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `KeyboardInputProviderAcquireFocusEvent`, `AddKeyboardInputProviderAcquireFocusHandler`, `RemoveKeyboardInputProviderAcquireFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyboardInputProviderAcquireFocusEventHandler handler)` | The window system gave or refused the keyboard. Throws `ArgumentException` when the element is not an input element. |
| `PreviewKeyboardInputProviderAcquireFocusEvent`, `AddPreviewKeyboardInputProviderAcquireFocusHandler`, `RemovePreviewKeyboardInputProviderAcquireFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, KeyboardInputProviderAcquireFocusEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |

</details>

<details>
<summary><code>FocusManager</code> members</summary>

Methods throw `ArgumentNullException` for a `null` element.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetFocusedElement`, `SetFocusedElement` | method | `IInputElement GetFocusedElement(DependencyObject element)`, `void SetFocusedElement(DependencyObject element, IInputElement value)` | Reads or sets the remembered focus of a scope. |
| `GetIsFocusScope`, `SetIsFocusScope` | method | `bool GetIsFocusScope(DependencyObject element)`, `void SetIsFocusScope(DependencyObject element, bool value)` | Says if an element is a focus scope. |
| `GetFocusScope` | method | `DependencyObject GetFocusScope(DependencyObject element)` | Returns the scope that holds an element. `GetFocusScope` throws `InvalidOperationException` when the parents form a loop. |
| `FocusedElementProperty`, `IsFocusScopeProperty` | field | `DependencyProperty` | The identifiers of the two attached properties. |
| `GotFocusEvent`, `AddGotFocusHandler`, `RemoveGotFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, RoutedEventHandler handler)` | An element received focus in its scope. Throws `ArgumentException` for an object that is not an input element. |
| `LostFocusEvent`, `AddLostFocusHandler`, `RemoveLostFocusHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, RoutedEventHandler handler)` | An element lost focus in its scope. Throws `ArgumentException` when the element is not an input element. |

</details>

### Keyboard event args

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `KeyboardEventArgs` | class | The base class for keyboard events. | `KeyboardDevice` |
| `KeyboardEventHandler` | delegate | Handles a basic keyboard event. | Takes the sender and `KeyboardEventArgs`. |
| `KeyEventArgs` | class | Carries the key of `KeyDown` or `KeyUp`. | `Key`, `SystemKey`, `IsRepeat`, `IsDown`, `IsUp`, `IsToggled`, `ImeProcessedKey` (the key when the IME used it), `DeadCharProcessedKey` (the key when an accent used it), `InputSource` (the window) |
| `KeyEventHandler` | delegate | Handles `KeyDown` and `KeyUp`. | Takes the sender and `KeyEventArgs`. |
| `KeyboardFocusChangedEventArgs` | class | Says which element lost focus and which gained it. | `OldFocus`, `NewFocus` |
| `KeyboardFocusChangedEventHandler` | delegate | Handles the keyboard focus events. | Takes the sender and `KeyboardFocusChangedEventArgs`. |
| `KeyboardInputProviderAcquireFocusEventArgs` | class | Reports if the window system gave the app the keyboard. | `FocusAcquired` |
| `KeyboardInputProviderAcquireFocusEventHandler` | delegate | Handles that report. | Takes the sender and the event args above. |

<details>
<summary><code>KeyboardDevice</code> and <code>KeyEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsKeyDown`, `IsKeyUp`, `IsKeyToggled`, `GetKeyStates` | method | `bool IsKeyDown(Key key)`, `bool IsKeyUp(Key key)`, `bool IsKeyToggled(Key key)`, `KeyStates GetKeyStates(Key key)` | On `KeyboardDevice`, `IsKeyDown`, `IsKeyUp`, `IsKeyToggled` and `GetKeyStates` throw `InvalidEnumArgumentException` for an undefined key. |
| `KeyEventArgs` | constructor | `KeyEventArgs(KeyboardDevice keyboard, PresentationSource inputSource, int timestamp, Key key)` | The `KeyEventArgs` constructor throws `ArgumentException` for `Key.None`. |

</details>

## Typing and input methods

A **text composition** is text that is being built from one or more key presses. See [input method editors](../platform/text-input-and-ime.md).

### Composed text

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextComposition` | class | The text being typed. | `Text`, `CompositionText`, `SystemText`, `SystemCompositionText` (IME text made with Alt), `AutoComplete` (whether it finishes by itself, default `On`), `Complete` |
| `TextCompositionManager` | class | Starts, updates and finishes text compositions. | `StartComposition`, `UpdateComposition`, `CompleteComposition` |
| `TextCompositionEventArgs` | class | Carries the text of `TextInput`. | `Text`, `TextComposition`, `ControlText` |
| `TextCompositionEventHandler` | delegate | Handles `TextInput`. | Takes the sender and `TextCompositionEventArgs`. |
| `TextCompositionAutoComplete` | enum | Says if a composition finishes by itself. | Values: `Off`, `On` |

<details>
<summary><code>TextCompositionManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StartComposition` | method | `bool StartComposition(TextComposition composition)` | Starts a composition. Throws `ArgumentException` when it already started. |
| `UpdateComposition` | method | `bool UpdateComposition(TextComposition composition)` | Reports new text for a started composition. Throws `ArgumentException` when it has not started. |
| `CompleteComposition` | method | `bool CompleteComposition(TextComposition composition)` | Finishes a composition. `CompleteComposition` throws `ArgumentException` when the composition has not started, has finished or has no input manager. |
| `TextInputStartEvent`, `AddTextInputStartHandler`, `RemoveTextInputStartHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, TextCompositionEventHandler handler)` | Composing began. Throws `ArgumentException` when the element is not an input element. |
| `PreviewTextInputStartEvent`, `AddPreviewTextInputStartHandler`, `RemovePreviewTextInputStartHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, TextCompositionEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `TextInputUpdateEvent`, `AddTextInputUpdateHandler`, `RemoveTextInputUpdateHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, TextCompositionEventHandler handler)` | The composed text changed. Throws `ArgumentException` when the element is not an input element. |
| `PreviewTextInputUpdateEvent`, `AddPreviewTextInputUpdateHandler`, `RemovePreviewTextInputUpdateHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, TextCompositionEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `TextInputEvent`, `AddTextInputHandler`, `RemoveTextInputHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, TextCompositionEventHandler handler)` | The final text is ready. Throws `ArgumentException` when the element is not an input element. |
| `PreviewTextInputEvent`, `AddPreviewTextInputHandler`, `RemovePreviewTextInputHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, TextCompositionEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |

</details>

The `TextComposition` constructor that takes an `autoComplete` value throws `InvalidEnumArgumentException` when the value is undefined.

### Input scope

An input scope is a hint about the kind of text a box expects, such as a phone number. An on-screen keyboard or IME may use the hint.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InputScope` | class | The hint attached to an element. | `Names`, `PhraseList`, `RegularExpression`, `SrgsMarkup` (a speech grammar file) |
| `InputScopeName` | class | One kind of expected text. | `NameValue`, `AddText` (reads the XAML text) Setting `NameValue` to an undefined value throws `ArgumentException`. |
| `InputScopeNameValue` | enum | The list of kinds of text. | See the values below. |
| `InputScopePhrase` | class | One suggested word or phrase. | `Name`, `AddText` (reads the XAML text) |

<details>
<summary><code>InputScopeNameValue</code> values</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Default` | value | `0` | No special hint. |
| `Url` | value | `1` | A web address. |
| `FullFilePath`, `FileName` | value | `2`, `3` | A file path or a file name. |
| `EmailUserName`, `EmailSmtpAddress` | value | `4`, `5` | An email user name or full address. |
| `LogOnName` | value | `6` | A sign-in name. |
| `PersonalFullName`, `PersonalNamePrefix`, `PersonalGivenName`, `PersonalMiddleName`, `PersonalSurname`, `PersonalNameSuffix` | value | `7`, `8`, `9`, `10`, `11`, `12` | A person's name or part of it. |
| `PostalAddress`, `PostalCode`, `AddressStreet`, `AddressStateOrProvince`, `AddressCity`, `AddressCountryName`, `AddressCountryShortName` | value | `13`, `14`, `15`, `16`, `17`, `18`, `19` | A postal address or part of it. |
| `CurrencyAmountAndSymbol`, `CurrencyAmount`, `CurrencyChinese` | value | `20`, `21`, `42` | Money. |
| `Date`, `DateMonth`, `DateDay`, `DateYear`, `DateMonthName`, `DateDayName` | value | `22`, `23`, `24`, `25`, `26`, `27` | A date or part of it. |
| `Time`, `TimeHour`, `TimeMinorSec` | value | `36`, `37`, `38` | A time or part of it. |
| `Digits`, `Number` | value | `28`, `29` | Digits only, or a number. |
| `OneChar` | value | `30` | One character. |
| `Password` | value | `31` | A password. |
| `TelephoneNumber`, `TelephoneCountryCode`, `TelephoneAreaCode`, `TelephoneLocalNumber` | value | `32`, `33`, `34`, `35` | A phone number or part of it. |
| `NumberFullWidth`, `AlphanumericHalfWidth`, `AlphanumericFullWidth` | value | `39`, `40`, `41` | Numbers or letters in a narrow or wide form. |
| `Hiragana`, `KatakanaHalfWidth`, `KatakanaFullWidth`, `Hanja`, `Bopomofo` | value | `44`, `45`, `46`, `47`, `43` | A kind of East Asian writing. |
| `PhraseList`, `RegularExpression`, `Srgs`, `Xml` | value | `-1`, `-2`, `-3`, `-4` | The hint comes from `PhraseList`, `RegularExpression`, a speech grammar or XML. |

</details>

> [!NOTE]
> **These types take only text in XAML.** This applies to `InputScopeName` and `InputScopePhrase`. Their `AddChild` method throws `NotImplementedException`, as in WPF.

### Input method state

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InputMethod` | class | Reads and sets the state of the system's IME. | `Current`, `ImeState`, `SetIsInputMethodEnabled`, `SetInputScope`, `ShowConfigureUI` (more below) |
| `InputMethodState` | enum | A switch that can also be left alone. | Values: `Off`, `On`, `DoNotCare` |
| `InputMethodStateChangedEventArgs` | class | Says which IME setting changed. | `IsImeStateChanged`, `IsImeConversionModeChanged`, `IsImeSentenceModeChanged`, `IsMicrophoneStateChanged`, `IsHandwritingStateChanged`, `IsSpeechModeChanged` |
| `InputMethodStateChangedEventHandler` | delegate | Handles `StateChanged`. | Takes the sender and the event args above. |
| `ImeConversionModeValues` | enum | How the IME turns keys into characters. You can combine values. | Values: `DoNotCare`, `Native`, `Katakana`, `FullShape`, `Roman`, `CharCode`, `NoConversion`, `Eudc`, `Symbol`, `Fixed`, `Alphanumeric` |
| `ImeSentenceModeValues` | enum | How the IME guesses whole sentences. | Values: `DoNotCare`, `None`, `PluralClause`, `SingleConversion`, `Automatic`, `PhrasePrediction`, `Conversation` |
| `SpeechMode` | enum | The mode of speech input. | Values: `Dictation`, `Command`, `Indeterminate` |

<details>
<summary><code>InputMethod</code> members</summary>

Setting a state throws `InvalidOperationException` from a thread other than the one that owns the object. Attached property methods throw `ArgumentNullException` for a `null` target.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Current` | property | `InputMethod` | The input method of this thread. |
| `ImeState` | property | `InputMethodState` | Turns the IME on or off. Default: `DoNotCare`. |
| `ImeConversionMode` | property | `ImeConversionModeValues` | How keys turn into characters. Default: `DoNotCare`. |
| `ImeSentenceMode` | property | `ImeSentenceModeValues` | How sentences are guessed. Default: `DoNotCare`. |
| `MicrophoneState` | property | `InputMethodState` | Turns the microphone input on or off. Default: `DoNotCare`. |
| `HandwritingState` | property | `InputMethodState` | Turns handwriting input on or off. Default: `DoNotCare`. |
| `SpeechMode` | property | `SpeechMode` | The speech mode. Default: `Indeterminate`. |
| `CanShowConfigurationUI`, `CanShowRegisterWordUI` | property | `bool` | `true` when the system offers that dialog. Default: `false` with no platform service. |
| `ShowConfigureUI`, `ShowRegisterWordUI` | method | `void ShowConfigureUI()`, `void ShowConfigureUI(UIElement element)`, `void ShowRegisterWordUI()`, `void ShowRegisterWordUI(string registeredText)`, `void ShowRegisterWordUI(UIElement element, string registeredText)` | Opens the settings or word dialog. |
| `StateChanged` | event | `InputMethodStateChangedEventHandler` | Raised when a state changes. |
| `GetInputScope`, `SetInputScope` | method | `InputScope GetInputScope(DependencyObject target)`, `void SetInputScope(DependencyObject target, InputScope value)` | Reads or sets the input hint of an element. |
| `GetIsInputMethodEnabled`, `SetIsInputMethodEnabled` | method | `bool GetIsInputMethodEnabled(DependencyObject target)`, `void SetIsInputMethodEnabled(DependencyObject target, bool value)` | Allows or blocks the IME on an element. |
| `GetIsInputMethodSuspended`, `SetIsInputMethodSuspended` | method | `bool GetIsInputMethodSuspended(DependencyObject target)`, `void SetIsInputMethodSuspended(DependencyObject target, bool value)` | Pauses the IME on an element. |
| `GetPreferredImeState`, `SetPreferredImeState`, `GetPreferredImeConversionMode`, `SetPreferredImeConversionMode`, `GetPreferredImeSentenceMode`, `SetPreferredImeSentenceMode` | method | `InputMethodState GetPreferredImeState(DependencyObject target)`, `void SetPreferredImeState(DependencyObject target, InputMethodState value)`, `ImeConversionModeValues GetPreferredImeConversionMode(DependencyObject target)`, `void SetPreferredImeConversionMode(DependencyObject target, ImeConversionModeValues value)`, `ImeSentenceModeValues GetPreferredImeSentenceMode(DependencyObject target)`, `void SetPreferredImeSentenceMode(DependencyObject target, ImeSentenceModeValues value)` | The settings an element asks for when it gets focus. |
| `InputScopeProperty`, `IsInputMethodEnabledProperty`, `IsInputMethodSuspendedProperty`, `PreferredImeStateProperty`, `PreferredImeConversionModeProperty`, `PreferredImeSentenceModeProperty` | field | `DependencyProperty` | The identifiers of those attached properties. |

</details>

> [!IMPORTANT]
> **Limit: IME dialogs need system support.** `CanShowConfigurationUI` is `false` when the platform offers no dialog. Check it before you call `ShowConfigureUI`.

### Keyboard language

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InputLanguageManager` | class | Reads and changes the current keyboard language. | `Current`, `CurrentInputLanguage`, `AvailableInputLanguages`, `InputLanguageChanged`, `InputLanguageChanging` |
| `IInputLanguageSource` | interface | Supplies the languages to the manager. | `CurrentInputLanguage`, `InputLanguageList`, `Initialize`, `Uninitialize` (runs when another source replaces it) |
| `InputLanguageEventArgs` | abstract class | Carries the old and new language. | `PreviousLanguage`, `NewLanguage` |
| `InputLanguageChangingEventArgs` | class | Lets your code refuse a language change. | `Rejected` |
| `InputLanguageChangedEventArgs` | class | Reports a finished language change. | `NewLanguage` |
| `InputLanguageEventHandler` | delegate | Handles the language events. | Takes the sender and `InputLanguageEventArgs`. |

<details>
<summary><code>InputLanguageManager</code> members</summary>

Changing methods throw `InvalidOperationException` off the owning thread and `ArgumentNullException` for a `null` argument.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Current` | property | `InputLanguageManager` | The manager of this thread. |
| `CurrentInputLanguage` | property | `CultureInfo` | The keyboard language. Default: the Windows layout, or the current culture elsewhere. |
| `AvailableInputLanguages` | property | `IEnumerable` | The languages to choose from. Limit: it is empty outside Windows with no registered source. |
| `InputLanguageChanging`, `InputLanguageChanged` | event | `InputLanguageEventHandler` | A change is about to happen, or has happened. |
| `RegisterInputLanguageSource` | method | `void RegisterInputLanguageSource(IInputLanguageSource inputLanguageSource)` | Lets a host supply the languages. |
| `ReportInputLanguageChanging`, `ReportInputLanguageChanged` | method | `bool ReportInputLanguageChanging(CultureInfo newLanguageId, CultureInfo previousLanguageId)`, `void ReportInputLanguageChanged(CultureInfo newLanguageId, CultureInfo previousLanguageId)` | A source calls these to raise the events. The first returns `false` when a handler rejects the change. |
| `InputLanguageProperty` | field | `DependencyProperty` | The language an element asks for when it gets focus. Default: the invariant culture. |
| `RestoreInputLanguageProperty` | field | `DependencyProperty` | Restores the old language when focus leaves. Default: `false`. |
| `GetInputLanguage`, `SetInputLanguage`, `GetRestoreInputLanguage`, `SetRestoreInputLanguage` | method | `CultureInfo GetInputLanguage(DependencyObject target)`, `void SetInputLanguage(DependencyObject target, CultureInfo inputLanguage)`, `bool GetRestoreInputLanguage(DependencyObject target)`, `void SetRestoreInputLanguage(DependencyObject target, bool restore)` | Read and set those two attached properties. |

</details>

Some systems do not let an app switch the keyboard layout. Setting `CurrentInputLanguage` then changes nothing.

## Mouse

Use the static `Mouse` class to read the mouse. **Mouse capture** sends all mouse input to one element, even when the pointer leaves it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Mouse` | class | Reads the mouse, captures it and changes the cursor. | `GetPosition`, `LeftButton`, `Capture`, `Captured`, `OverrideCursor` |
| `MouseDevice` | abstract class | The mouse behind the `Mouse` class. | `GetPosition`, `GetButtonState`, `Capture`, `DirectlyOver`, `MiddleButton`, `RightButton`, `SetCursor`, `UpdateCursor`, `Synchronize`, `GetScreenPosition` and `GetClientPosition` (protected, raw positions) |
| `MouseButton` | enum | Names a mouse button. | Values: `Left`, `Middle`, `Right`, `XButton1`, `XButton2` |
| `MouseButtonState` | enum | Says if a button is up or down. | Values: `Released`, `Pressed` |
| `CaptureMode` | enum | Says what keeps the captured input. | Values: `None`, `Element`, `SubTree` |

<details>
<summary><code>Mouse</code> members</summary>

The handler methods take an element and a delegate.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MouseWheelDeltaForOneLine` | field | `int` | The wheel amount for one line: 120. |
| `PrimaryDevice` | property | `MouseDevice` | The mouse device. |
| `Captured`, `DirectlyOver` | property | `IInputElement` | The element that holds capture, or that is under the pointer. |
| `LeftButton`, `MiddleButton`, `RightButton`, `XButton1`, `XButton2` | property | `MouseButtonState` | Whether each button is down. |
| `OverrideCursor` | property | `Cursor` | A cursor for the whole app. Default: `null`. |
| `Capture` | method | `bool Capture(IInputElement? element)`, `bool Capture(IInputElement? element, CaptureMode captureMode)` | Sends all mouse input to one element, or releases it with `null`. |
| `GetPosition` | method | `Point GetPosition(IInputElement relativeTo)` | The pointer position relative to an element. `GetPosition` throws `ArgumentException` when `relativeTo` is not a visual, such as a `ContentElement`. |
| `GetIntermediatePoints` | method | `int GetIntermediatePoints(IInputElement relativeTo, Point[] points)` | Fills an array with recent positions and returns the count. `GetIntermediatePoints` throws `ArgumentException` when `relativeTo` is not a visual. |
| `SetCursor`, `UpdateCursor`, `Synchronize` | method | `bool SetCursor(Cursor cursor)`, `void UpdateCursor()`, `void Synchronize()` | Sets the cursor, applies it again, or reads the mouse again. |
| `MouseMoveEvent`, `AddMouseMoveHandler`, `RemoveMouseMoveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseEventHandler handler)` | The pointer moved. Throws `ArgumentException` when the element is not an input element. |
| `PreviewMouseMoveEvent`, `AddPreviewMouseMoveHandler`, `RemovePreviewMouseMoveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `MouseDownEvent`, `AddMouseDownHandler`, `RemoveMouseDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseButtonEventHandler handler)` | A button was pressed. Throws `ArgumentException` when the element is not an input element. |
| `PreviewMouseDownEvent`, `AddPreviewMouseDownHandler`, `RemovePreviewMouseDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseButtonEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `MouseUpEvent`, `AddMouseUpHandler`, `RemoveMouseUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseButtonEventHandler handler)` | A button was let go. Throws `ArgumentException` when the element is not an input element. |
| `PreviewMouseUpEvent`, `AddPreviewMouseUpHandler`, `RemovePreviewMouseUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseButtonEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `MouseWheelEvent`, `AddMouseWheelHandler`, `RemoveMouseWheelHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseWheelEventHandler handler)` | The wheel turned. Throws `ArgumentException` when the element is not an input element. |
| `PreviewMouseWheelEvent`, `AddPreviewMouseWheelHandler`, `RemovePreviewMouseWheelHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseWheelEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `MouseEnterEvent`, `AddMouseEnterHandler`, `RemoveMouseEnterHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseEventHandler handler)` | The pointer moved onto an element. Throws `ArgumentException` when the element is not an input element. |
| `MouseLeaveEvent`, `AddMouseLeaveHandler`, `RemoveMouseLeaveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseEventHandler handler)` | The pointer left an element. Throws `ArgumentException` when the element is not an input element. |
| `GotMouseCaptureEvent`, `AddGotMouseCaptureHandler`, `RemoveGotMouseCaptureHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseEventHandler handler)` | An element took the capture. Throws `ArgumentException` when the element is not an input element. |
| `LostMouseCaptureEvent`, `AddLostMouseCaptureHandler`, `RemoveLostMouseCaptureHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseEventHandler handler)` | An element lost the capture. Throws `ArgumentException` when the element is not an input element. |
| `QueryCursorEvent`, `AddQueryCursorHandler`, `RemoveQueryCursorHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, QueryCursorEventHandler handler)` | An element is asked for its cursor. Throws `ArgumentException` when the element is not an input element. |
| `PreviewMouseDownOutsideCapturedElementEvent`, `AddPreviewMouseDownOutsideCapturedElementHandler`, `RemovePreviewMouseDownOutsideCapturedElementHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseButtonEventHandler handler)` | A press outside the element that holds capture. Throws `ArgumentException` when the element is not an input element. |
| `PreviewMouseUpOutsideCapturedElementEvent`, `AddPreviewMouseUpOutsideCapturedElementHandler`, `RemovePreviewMouseUpOutsideCapturedElementHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, MouseButtonEventHandler handler)` | A release outside the element that holds capture. Throws `ArgumentException` when the element is not an input element. |

</details>

<details>
<summary><code>MouseDevice</code> and <code>MouseEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetButtonState` | method | `MouseButtonState GetButtonState(MouseButton mouseButton)` | `GetButtonState` throws `ArgumentOutOfRangeException` for an undefined button. |
| `GetPosition`, `GetClientPosition`, `GetScreenPosition` | method | `Point GetPosition(IInputElement relativeTo)`, `Point GetClientPosition()`, `Point GetScreenPosition()` | On `MouseDevice`, `GetPosition`, `GetClientPosition` and `GetScreenPosition` throw `InvalidOperationException` before any pointer position is known. `GetPosition` throws `ArgumentException` when `relativeTo` is not a visual. |
| `GetPosition` | method | `Point GetPosition(IInputElement relativeTo)` | On `MouseEventArgs`, `GetPosition` throws `InvalidOperationException` when the input recorded no position. `GetPosition` also throws `ArgumentException` when `relativeTo` is not a visual. |

</details>

### Mouse event args

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `MouseEventArgs` | class | The base class for mouse events. | `GetPosition`, `LeftButton`, `MiddleButton`, `RightButton`, `StylusDevice` |
| `MouseEventHandler` | delegate | Handles events such as `MouseMove`. | Takes the sender and `MouseEventArgs`. |
| `MouseButtonEventArgs` | class | Carries a button press or release. | `ChangedButton`, `ButtonState`, `ClickCount` |
| `MouseButtonEventHandler` | delegate | Handles button events. | Takes the sender and `MouseButtonEventArgs`. |
| `MouseWheelEventArgs` | class | Carries a wheel turn. | `Delta`, `IsHorizontal` |
| `MouseWheelEventHandler` | delegate | Handles `MouseWheel`. | Takes the sender and `MouseWheelEventArgs`. |
| `QueryCursorEventArgs` | class | Lets an element choose the cursor. | `Cursor` |
| `QueryCursorEventHandler` | delegate | Handles `QueryCursor`. | Takes the sender and `QueryCursorEventArgs`. |

## Cursors

The cursor is the picture that follows the mouse.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Cursors` | class | Holds the standard cursors. | `Arrow`, `Hand`, `IBeam`, `Wait`, `Cross`, `No` |
| `Cursor` | class | One cursor, standard or loaded from a `.cur` or `.ani` file or stream. | `new Cursor(path)`, `Dispose` |
| `CursorType` | enum | Names the standard cursors. | Values include `Arrow`, `Hand`, `IBeam`, `Wait`, `Cross`, `SizeAll` and `None` |

<details>
<summary><code>Cursors</code> and <code>CursorType</code> members</summary>

`Cursors` has one property per `CursorType` value. Linux uses the closest Wayland shape and macOS the closest AppKit cursor.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Arrow` | property | `Cursor` | The normal pointer. |
| `None` | property | `Cursor` | Hides the pointer. |
| `No` | property | `Cursor` | The action is not allowed. |
| `Hand` | property | `Cursor` | Over a link. |
| `IBeam` | property | `Cursor` | Over text. |
| `Cross` | property | `Cursor` | Crosshair. |
| `Pen` | property | `Cursor` | For drawing. Limit: Linux and macOS show a crosshair. |
| `Help` | property | `Cursor` | Help is available. |
| `Wait` | property | `Cursor` | The app is busy. Limit: macOS shows the arrow. |
| `AppStarting`, `ArrowCD` | property | `Cursor` | Busy but usable. Limit: macOS shows the arrow. |
| `UpArrow` | property | `Cursor` | An arrow pointing up. Limit: Linux and macOS show the normal pointer. |
| `SizeAll` | property | `Cursor` | Move in any direction. |
| `SizeNS`, `SizeWE` | property | `Cursor` | Resize up and down, or left and right. |
| `SizeNESW`, `SizeNWSE` | property | `Cursor` | Resize on a diagonal. Limit: macOS shows a crosshair. |
| `ScrollAll`, `ScrollNS`, `ScrollWE` | property | `Cursor` | Middle-click scrolling in many directions. |
| `ScrollN`, `ScrollS`, `ScrollW`, `ScrollE` | property | `Cursor` | Scrolling in one direction. |
| `ScrollNE`, `ScrollNW`, `ScrollSE`, `ScrollSW` | property | `Cursor` | Diagonal scrolling. Limit: macOS shows a crosshair. |

</details>

To make a cursor from a native handle, see `CursorInteropHelper` in [Windows interop](../platform/interop.md).

## Pen input

These types read a [stylus](../platform/touch-stylus-and-manipulation.md). A **stylus point** is one sample of the pen: its position and how hard it presses.

### Reading the pen

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Stylus` | class | Reads the current pen and changes how elements react to it. | `CurrentStylusDevice`, `Capture`, `SetIsPressAndHoldEnabled`, `SetIsTapFeedbackEnabled` |
| `StylusDevice` | class | One pen or contact. | `GetPosition`, `GetStylusPoints`, `Inverted`, `InAir`, `InRange`, `IsValid`, `DirectlyOver`, `StylusButtons`, `Synchronize`, `TabletDevice` |
| `StylusDeviceCollection` | class | The pens of a tablet. | A read-only list of `StylusDevice`. |
| `StylusButton` | class | One button on a pen. | `Name`, `Guid`, `StylusButtonState` |
| `StylusButtonCollection` | class | The buttons of a pen. | `GetStylusButtonByGuid` |
| `StylusButtonState` | enum | Says if a pen button is pressed. | Values: `Up`, `Down` |
| `SystemGesture` | enum | A simple action that the system reads from the pen. | Values: `None`, `Tap`, `RightTap`, `Drag`, `RightDrag`, `HoldEnter`, `HoldLeave`, `HoverEnter`, `HoverLeave`, `Flick`, `TwoFingerTap` |

<details>
<summary><code>Stylus</code> members</summary>

The handler methods take an element and a delegate.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CurrentStylusDevice` | property | `StylusDevice` | The pen in use, or `null`. |
| `Captured`, `DirectlyOver` | property | `IInputElement` | The element that holds capture, or that is under the pen. |
| `Capture` | method | `bool Capture(IInputElement element)`, `bool Capture(IInputElement element, CaptureMode captureMode)` | Sends all pen input to one element. |
| `Synchronize` | method | `void Synchronize()` | Reads the pen state again. |
| `GetIsPressAndHoldEnabled`, `SetIsPressAndHoldEnabled` | method | `bool GetIsPressAndHoldEnabled(DependencyObject element)`, `void SetIsPressAndHoldEnabled(DependencyObject element, bool enabled)` | Turns press and hold on or off. |
| `GetIsTapFeedbackEnabled`, `SetIsTapFeedbackEnabled`, `GetIsTouchFeedbackEnabled`, `SetIsTouchFeedbackEnabled` | method | `bool GetIsTapFeedbackEnabled(DependencyObject element)`, `void SetIsTapFeedbackEnabled(DependencyObject element, bool enabled)`, `bool GetIsTouchFeedbackEnabled(DependencyObject element)`, `void SetIsTouchFeedbackEnabled(DependencyObject element, bool enabled)` | Turns visual feedback on or off. |
| `GetIsFlicksEnabled`, `SetIsFlicksEnabled` | method | `bool GetIsFlicksEnabled(DependencyObject element)`, `void SetIsFlicksEnabled(DependencyObject element, bool enabled)` | Stores the flick setting. Limit: no flicks are raised. |
| `IsPressAndHoldEnabledProperty`, `IsTapFeedbackEnabledProperty`, `IsTouchFeedbackEnabledProperty`, `IsFlicksEnabledProperty` | field | `DependencyProperty` | The identifiers of those attached properties. |
| `StylusDownEvent`, `AddStylusDownHandler`, `RemoveStylusDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusDownEventHandler handler)` | The pen touched. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusDownEvent`, `AddPreviewStylusDownHandler`, `RemovePreviewStylusDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusDownEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusMoveEvent`, `AddStylusMoveHandler`, `RemoveStylusMoveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The pen moved while touching. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusMoveEvent`, `AddPreviewStylusMoveHandler`, `RemovePreviewStylusMoveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusUpEvent`, `AddStylusUpHandler`, `RemoveStylusUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The pen lifted. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusUpEvent`, `AddPreviewStylusUpHandler`, `RemovePreviewStylusUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusInAirMoveEvent`, `AddStylusInAirMoveHandler`, `RemoveStylusInAirMoveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The pen moved above the screen. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusInAirMoveEvent`, `AddPreviewStylusInAirMoveHandler`, `RemovePreviewStylusInAirMoveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusInRangeEvent`, `AddStylusInRangeHandler`, `RemoveStylusInRangeHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The pen came within reach of the screen. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusInRangeEvent`, `AddPreviewStylusInRangeHandler`, `RemovePreviewStylusInRangeHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusOutOfRangeEvent`, `AddStylusOutOfRangeHandler`, `RemoveStylusOutOfRangeHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The pen left reach. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusOutOfRangeEvent`, `AddPreviewStylusOutOfRangeHandler`, `RemovePreviewStylusOutOfRangeHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusEnterEvent`, `AddStylusEnterHandler`, `RemoveStylusEnterHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The pen moved onto an element. Throws `ArgumentException` when the element is not an input element. |
| `StylusLeaveEvent`, `AddStylusLeaveHandler`, `RemoveStylusLeaveHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | The pen left an element. Throws `ArgumentException` when the element is not an input element. |
| `StylusButtonDownEvent`, `AddStylusButtonDownHandler`, `RemoveStylusButtonDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusButtonEventHandler handler)` | A pen button was pressed. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusButtonDownEvent`, `AddPreviewStylusButtonDownHandler`, `RemovePreviewStylusButtonDownHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusButtonEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusButtonUpEvent`, `AddStylusButtonUpHandler`, `RemoveStylusButtonUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusButtonEventHandler handler)` | A pen button was let go. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusButtonUpEvent`, `AddPreviewStylusButtonUpHandler`, `RemovePreviewStylusButtonUpHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusButtonEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `StylusSystemGestureEvent`, `AddStylusSystemGestureHandler`, `RemoveStylusSystemGestureHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusSystemGestureEventHandler handler)` | The system read a gesture. Throws `ArgumentException` when the element is not an input element. |
| `PreviewStylusSystemGestureEvent`, `AddPreviewStylusSystemGestureHandler`, `RemovePreviewStylusSystemGestureHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusSystemGestureEventHandler handler)` | The same, on the way down. Throws `ArgumentException` when the element is not an input element. |
| `GotStylusCaptureEvent`, `AddGotStylusCaptureHandler`, `RemoveGotStylusCaptureHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | An element took the capture. Throws `ArgumentException` when the element is not an input element. |
| `LostStylusCaptureEvent`, `AddLostStylusCaptureHandler`, `RemoveLostStylusCaptureHandler` | field and methods | `RoutedEvent`, `void Add(DependencyObject element, StylusEventHandler handler)` | An element lost the capture. Throws `ArgumentException` when the element is not an input element. |

</details>

> [!IMPORTANT]
> **Limit: RPF does not raise flick gestures.** `SystemGesture.Flick` exists so that WPF code compiles.

<details>
<summary><code>StylusDevice</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetPosition`, `GetStylusPoints` | method | `Point GetPosition(IInputElement relativeTo)`, `StylusPointCollection GetStylusPoints(IInputElement relativeTo)` | `GetPosition` and `GetStylusPoints` throw `InvalidOperationException` when the pen has no window or points yet. `GetPosition` and `GetStylusPoints` accept a `ContentElement` and measure from the element that hosts it. For a `ContentElement` with no host, they return window coordinates. `GetStylusPoints` with a description throws `ArgumentException` when that description is not a subset of the points' own description. |

</details>

### Stylus event args

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StylusEventArgs` | class | The base class for pen events. | `GetPosition`, `GetStylusPoints`, `Inverted`, `InAir` |
| `StylusEventHandler` | delegate | Handles events such as `StylusMove`. | Takes the sender and `StylusEventArgs`. |
| `StylusDownEventArgs` | class | Reports the pen touching the screen. | `TapCount` |
| `StylusDownEventHandler` | delegate | Handles `StylusDown`. | Takes the sender and `StylusDownEventArgs`. |
| `StylusButtonEventArgs` | class | Reports a pen button press. | `StylusButton` |
| `StylusButtonEventHandler` | delegate | Handles the pen button events. | Takes the sender and `StylusButtonEventArgs`. |
| `StylusSystemGestureEventArgs` | class | Reports a `SystemGesture`. | `SystemGesture` |
| `StylusSystemGestureEventHandler` | delegate | Handles `StylusSystemGesture`. | Takes the sender and the event args above. |

### Stylus points

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StylusPoint` | struct | One sample of the pen. | `X`, `Y`, `PressureFactor` (0 to 1, else `ArgumentOutOfRangeException`), `ToPoint`, `GetPropertyValue`, `HasProperty`, `Description`, `MaxXY` and `MinXY` (the limits of `X` and `Y`) |
| `StylusPointCollection` | class | The samples of one line. Ink strokes use it. | `Add`, `Clone`, `Reformat`, `Changed`, `Description`, `ToHiMetricArray` (the values in 0.01 mm units) |
| `StylusPointDescription` | class | Lists which values each sample holds. | `GetStylusPointProperties`, `PropertyCount`, `AreCompatible`, `HasProperty`, `GetPropertyInfo`, `IsSubsetOf`, `GetCommonDescription` |
| `StylusPointProperty` | class | One kind of value in a sample, such as pressure. | `Id`, `IsButton` |
| `StylusPointPropertyInfo` | class | The range and unit of one value. | `Minimum`, `Maximum`, `Resolution`, `Unit` |
| `StylusPointPropertyUnit` | enum | The unit of a value. | Values: `None`, `Inches`, `Centimeters`, `Degrees`, `Radians`, `Seconds`, `Pounds`, `Grams` |
| `StylusPointProperties` | class | Holds the standard kinds of value. | `X`, `Y`, `NormalPressure`, `XTiltOrientation`, `TipButton`, `BarrelButton` |

<details>
<summary><code>StylusPointProperties</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `X`, `Y`, `Z` | field | `StylusPointProperty` | Position. `Z` is the height above the screen. |
| `Width`, `Height` | field | `StylusPointProperty` | The size of the contact. |
| `NormalPressure`, `TangentPressure`, `ButtonPressure` | field | `StylusPointProperty` | Pressure of the tip, barrel or button. |
| `SystemTouch` | field | `StylusPointProperty` | Says if the system treats the contact as touch. |
| `PacketStatus`, `SerialNumber` | field | `StylusPointProperty` | Hardware status and number. |
| `XTiltOrientation`, `YTiltOrientation`, `AzimuthOrientation`, `AltitudeOrientation`, `TwistOrientation` | field | `StylusPointProperty` | The angle of the pen. |
| `PitchRotation`, `RollRotation`, `YawRotation` | field | `StylusPointProperty` | How the pen is turned. |
| `TipButton`, `SecondaryTipButton`, `BarrelButton` | field | `StylusPointProperty` | The pen buttons. |

</details>

<details>
<summary>Stylus point members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StylusPoint` | constructor | `StylusPoint(double x, double y, float pressureFactor, StylusPointDescription stylusPointDescription, int[] additionalValues)` | The `StylusPoint` constructor throws `ArgumentException` when the extra values do not match the description. |
| `GetPropertyValue` | method | `int GetPropertyValue(StylusPointProperty stylusPointProperty)` | `GetPropertyValue` throws `ArgumentException` for a property the point lacks. |
| `SetPropertyValue` | method | `void SetPropertyValue(StylusPointProperty stylusPointProperty, int value)` | `SetPropertyValue` throws `ArgumentException` for a missing property. It throws `ArgumentOutOfRangeException` for a button value other than 0 or 1. |
| `Reformat` | method | `StylusPointCollection Reformat(StylusPointDescription subsetToReformatTo)` | `Reformat` throws `ArgumentException` when the new description is not a subset. |
| `StylusPointDescription` | constructor | `StylusPointDescription(IEnumerable<StylusPointPropertyInfo> stylusPointPropertyInfos)` | The `StylusPointDescription` constructor throws `ArgumentException` for a missing X, Y or pressure, duplicates, misplaced buttons or over 31 buttons. |
| `GetPropertyInfo` | method | `StylusPointPropertyInfo GetPropertyInfo(StylusPointProperty stylusPointProperty)` | `GetPropertyInfo` throws `ArgumentException` for a property that is not in the description. |
| `StylusPointProperty` | constructor | `StylusPointProperty(Guid identifier, bool isButton)` | The `StylusPointProperty` constructor throws `ArgumentException` when `isButton` does not match a known identifier. |
| `StylusPointPropertyInfo` | constructor | `StylusPointPropertyInfo(StylusPointProperty stylusPointProperty, int minimum, int maximum, StylusPointPropertyUnit unit, float resolution)` | The `StylusPointPropertyInfo` constructor throws `InvalidEnumArgumentException` for an undefined unit. It throws `ArgumentException` when the maximum is below the minimum or the resolution is negative. |

</details>

### Tablets

A **tablet device** is a pen or touch surface connected to the computer. Most apps do not need these types.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Tablet` | class | Finds the connected tablets. | `TabletDevices`, `CurrentTabletDevice` |
| `TabletDevice` | class | One connected tablet. | `Name`, `Type`, `StylusDevices`, `SupportedStylusPointProperties`, `ProductId` |
| `TabletDeviceCollection` | class | The list of tablets. | `Count`, indexer |
| `TabletDeviceType` | enum | Says if a device is a pen or touch surface. | Values: `Stylus`, `Touch` |
| `TabletHardwareCapabilities` | enum | What a tablet can do. | Values: `None`, `Integrated`, `StylusMustTouch`, `HardProximity`, `StylusHasPhysicalIds`, `SupportsPressure` |

The tablet list stays empty until a tablet is connected.

## Touch

Touch is input from a finger on a screen. Handle the `TouchDown`, `TouchMove` and `TouchUp` events of an element.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TouchDevice` | abstract class | One finger on the screen. | `Id`, `Capture`, `GetTouchPoint`, `GetIntermediateTouchPoints`, `Updated` (more below) |
| `TouchPoint` | class | Where one finger is. | `Position`, `Size`, `Bounds`, `Action` |
| `TouchPointCollection` | class | A list of touch points. | A collection of `TouchPoint`. |
| `TouchAction` | enum | What the finger just did. | Values: `Down`, `Move`, `Up` |
| `TouchEventArgs` | class | Carries a touch event. | `TouchDevice`, `GetTouchPoint` |
| `Touch` | class | Offers one event for all fingers at once. | `FrameReported` |
| `TouchFrameEventArgs` | class | Carries all fingers of one moment. | `GetTouchPoints`, `GetPrimaryTouchPoint`, `Timestamp`, `SuspendMousePromotionUntilTouchUp` (stops these fingers acting as a mouse) `GetTouchPoints` and `GetPrimaryTouchPoint` throw `ArgumentException` when the element is not a visual. |
| `TouchFrameEventHandler` | delegate | Handles `FrameReported`. | Takes the sender and `TouchFrameEventArgs`. |

<details>
<summary><code>TouchDevice</code> members</summary>

Report and capture calls throw `InvalidOperationException` off the owning thread.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Id` | property | `int` | The number of this finger. |
| `Captured`, `CaptureMode`, `DirectlyOver` | property | `IInputElement`, `CaptureMode` | The capture target, how capture works, and the element under the finger. |
| `IsActive` | property | `bool` | `true` while the finger is being tracked. |
| `Capture` | method | `bool Capture(IInputElement element)`, `bool Capture(IInputElement element, CaptureMode captureMode)` | Sends all input of this finger to one element. Throws `ArgumentException` for an element that is not a `UIElement`, `ContentElement` or `UIElement3D`. `Capture` throws `InvalidOperationException` when it ends a manipulation while another finger on that element has no contact point. |
| `GetTouchPoint`, `GetIntermediateTouchPoints` | method | `TouchPoint GetTouchPoint(IInputElement relativeTo)`, `TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo)` | Where the finger is, or was since the last event. |
| `Synchronize` | method | `void Synchronize()` | Reads the state again. |
| `Activated`, `Deactivated`, `Updated` | event | `EventHandler` | Tracking started, stopped or the finger changed. |
| `Activate`, `Deactivate` | method | `void Activate()`, `void Deactivate()` | Protected. A device starts or stops tracking. `Activate` throws `InvalidOperationException` when already active. |
| `ReportDown`, `ReportMove`, `ReportUp` | method | `bool ReportDown()`, `bool ReportMove()`, `bool ReportUp()` | Protected. A device reports what the finger did. `ReportDown` and `ReportUp` throw `InvalidOperationException` when they end a manipulation while another finger on that element has no contact point. |
| `SetActiveSource` | method | `void SetActiveSource(PresentationSource activeSource)` | Protected. Names the window the finger is on. |

</details>

> [!TIP]
> **Prefer the element's touch events.** Use them instead of `Touch.FrameReported`. `FrameReported` is an older WPF way that tracks the whole app.

## Manipulation

See [Move, resize and rotate with fingers](../platform/touch-stylus-and-manipulation.md#move-resize-and-rotate-with-fingers) for manipulation and inertia.

### Manipulation control and values

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Manipulation` | class | Controls a manipulation from code. | `SetManipulationMode`, `AddManipulator`, `RemoveManipulator`, `StartInertia`, `CompleteManipulation`, `IsManipulationActive`, `SetManipulationParameter` (extra tuning). Most throw `InvalidOperationException` with no active manipulation. |
| `IManipulator` | interface | Anything that can move an element, such as a finger. | `Id`, `GetPosition`, `Updated`, `ManipulationEnded` (tells it the manipulation stopped) |
| `ManipulationModes` | enum | Which movements are allowed. | Values: `None`, `TranslateX`, `TranslateY`, `Translate`, `Rotate`, `Scale`, `All` |
| `ManipulationDelta` | class | How much moved, turned and grew. | `Translation`, `Rotation`, `Scale`, `Expansion` |
| `ManipulationVelocities` | class | How fast the movement is. | `LinearVelocity`, `AngularVelocity`, `ExpansionVelocity` |
| `ManipulationPivot` | class | A center point that lets one finger rotate. | `Center`, `Radius` |

<details>
<summary><code>Manipulation</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SetManipulationContainer`, `SetManipulationPivot` | method | `void SetManipulationContainer(UIElement element, IInputElement? container)`, `void SetManipulationPivot(UIElement element, ManipulationPivot? pivot)` | `SetManipulationContainer` and `SetManipulationPivot` throw `InvalidOperationException` with no active manipulation. |

</details>

### Inertia

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InertiaTranslationBehavior` | class | How a moving element slows down. | `InitialVelocity`, `DesiredDeceleration`, `DesiredDisplacement` |
| `InertiaRotationBehavior` | class | How a turning element slows down. | `InitialVelocity`, `DesiredDeceleration`, `DesiredRotation` |
| `InertiaExpansionBehavior` | class | How a resizing element slows down. | `InitialVelocity`, `DesiredDeceleration`, `DesiredExpansion`, `InitialRadius` |

<details>
<summary>Inertia behavior members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DesiredDeceleration` | property | `double` | How fast the movement slows. `DesiredDeceleration` throws `ArgumentOutOfRangeException` when set to `NaN` or infinity. |
| `DesiredDisplacement` | property | `double` | How far a translation goes. `DesiredDisplacement` throws `ArgumentOutOfRangeException` when set to `NaN` or infinity. |
| `DesiredRotation` | property | `double` | How far a rotation turns. `DesiredRotation` throws `ArgumentOutOfRangeException` when set to `NaN` or infinity. |

</details>

### Manipulation event args

All these classes have `Manipulators` and `ManipulationContainer`. The container is the element that positions are measured from.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ManipulationStartingEventArgs` | class | Sets up a manipulation before it begins. | `Mode`, `Pivot`, `IsSingleTouchEnabled`, `Cancel`, `SetManipulationParameter` (extra tuning) Setting `Mode` to an undefined flag throws `ArgumentException`. |
| `ManipulationStartedEventArgs` | class | Reports that movement began. | `ManipulationOrigin`, `Complete` |
| `ManipulationDeltaEventArgs` | class | Reports movement since the last event. | `DeltaManipulation`, `CumulativeManipulation`, `Velocities`, `IsInertial`, `ReportBoundaryFeedback` |
| `ManipulationInertiaStartingEventArgs` | class | Sets how the element slows down. | `TranslationBehavior`, `RotationBehavior`, `ExpansionBehavior`, `InitialVelocities`, `SetInertiaParameter` (extra tuning) |
| `ManipulationCompletedEventArgs` | class | Reports the end. | `TotalManipulation`, `FinalVelocities` |
| `ManipulationBoundaryFeedbackEventArgs` | class | Reports movement past a limit, such as the end of a list. | `BoundaryFeedback` |

## Stylus plug-ins

The namespace `System.Windows.Input.StylusPlugIns` lets code see pen data before the element gets its events. A **plug-in** is an object you add to an element's `StylusPlugIns` collection. This is an advanced feature for custom ink drawing. Use an [InkCanvas](../controls/ink-canvas.md) for ordinary handwriting.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StylusPlugIn` | abstract class | The base class for your plug-in. | `OnStylusDown`, `OnStylusMove`, `OnStylusUp`, `Enabled` (default `true`), `ElementBounds`, `IsActiveForInput` |
| `StylusPlugInCollection` | class | The plug-ins of an element. | A collection of `StylusPlugIn`. |
| `RawStylusInput` | class | Pen data that a plug-in can read and change. | `GetStylusPoints`, `SetStylusPoints`, `NotifyWhenProcessed`, `StylusDeviceId`, `TabletDeviceId` |
| `DynamicRenderer` | class | Draws ink while the pen is still down. | `DrawingAttributes`, `RootVisual`, `Reset`, `GetDispatcher` (protected, `null` until the visuals exist) |

> [!WARNING]
> **Watch out: plug-ins run on the UI thread.** WPF runs them on a separate pen thread, but RPF does not. Slow plug-in code freezes your window, so keep it short.

A plug-in gets input when the pen is over the bounds of its element, or the element holds capture. A hit test does not decide it.

<details>
<summary><code>RawStylusInput</code> and <code>DynamicRenderer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SetStylusPoints` | method | `void SetStylusPoints(StylusPointCollection stylusPoints)` | `SetStylusPoints` throws `ArgumentException` for an empty collection or an incompatible description. |
| `NotifyWhenProcessed` | method | `void NotifyWhenProcessed(object callbackData)` | `NotifyWhenProcessed` throws `InvalidOperationException` outside a plug-in's input callbacks. |
| `Reset` | method | `void Reset(StylusDevice stylusDevice, StylusPointCollection stylusPoints)` | Restarts the drawn ink. `Reset` throws `ArgumentException` when the pen, or the left mouse button, is up. |

</details>

The namespace `System.Windows.Input.StylusWisp` has one type. WISP is the old Windows pen system.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `WispTabletDeviceCollection` | class | The WPF class for a WISP tablet list. You cannot create it. | Same as `TabletDeviceCollection`. |

## The input pipeline

These types are for rare tools that watch or create input for the whole app. Normal apps use the element events instead.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `InputManager` | class | Passes all input of a thread through its stages. | `Current`, `PreProcessInput`, `PostProcessInput`, `ProcessInput` |
| `InputDevice` | abstract class | The base class for keyboard, mouse, pen and touch devices. | `Target`, `ActiveSource` |
| `InputEventArgs` | class | The base class for input events. | `Device`, `Timestamp` |
| `InputEventHandler` | delegate | Handles a basic input event. | Takes the sender and `InputEventArgs`. |
| `InputType` | enum | The kind of input. | Values: `Keyboard`, `Mouse`, `Stylus`, `Hid`, `Text`, `Command` |
| `InputMode` | enum | Says if input came while the window was active. | Values: `Foreground`, `Sink` |
| `StagingAreaInputItem` | class | One input report waiting to be handled. | `Input`, `GetData`, `SetData` |
| `NotifyInputEventArgs` | class | Reports an input item. | `StagingItem`, `InputManager` |
| `NotifyInputEventHandler` | delegate | Handles that report. | Takes the sender and `NotifyInputEventArgs`. |
| `ProcessInputEventArgs` | class | Lets code add or remove items. | `PushInput`, `PopInput`, `PeekInput` |
| `ProcessInputEventHandler` | delegate | Handles processing stages. | Takes the sender and `ProcessInputEventArgs`. |
| `PreProcessInputEventArgs` | class | Lets code cancel input before it is handled. | `Cancel`, `Canceled` |
| `PreProcessInputEventHandler` | delegate | Handles `PreProcessInput`. | Takes the sender and the event args above. |

<details>
<summary><code>InputManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Current` | property | `InputManager` | The input manager of this thread. |
| `InputProviders` | property | `ICollection` | A list of input providers. Limit: RPF leaves it empty. |
| `PrimaryKeyboardDevice`, `PrimaryMouseDevice`, `MostRecentInputDevice` | property | `KeyboardDevice`, `MouseDevice`, `InputDevice` | The keyboard, the mouse, and whichever was used last. |
| `ProcessInput` | method | `bool ProcessInput(InputEventArgs input)` | Sends one input event through the pipeline and returns `false` when it was canceled. |
| `PreProcessInput`, `PostProcessInput` | event | `PreProcessInputEventHandler`, `ProcessInputEventHandler` | Before and after an item is routed. |
| `PreNotifyInput`, `PostNotifyInput` | event | `NotifyInputEventHandler` | Tells observers before and after an item. |
| `HitTestInvalidatedAsync` | event | `EventHandler` | The element under the pointer may have changed. |
| `IsInMenuMode` | property | `bool` | `true` while a menu is active. |
| `PushMenuMode`, `PopMenuMode` | method | `void PushMenuMode(PresentationSource menuSite)`, `void PopMenuMode(PresentationSource menuSite)` | Enters or leaves menu mode. `PopMenuMode` throws `InvalidOperationException` when the source is not the innermost. |
| `EnterMenuMode`, `LeaveMenuMode` | event | `EventHandler` | Menu mode started or ended. |

</details>

## Converters and serializers

These are [type converters and value serializers](../fundamentals/xaml.md). You rarely call these.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CursorConverter` | class | Reads a cursor name such as `Hand`. | Standard converter methods. |
| `KeyGestureConverter` | class | Reads text such as `Ctrl+S`. | Standard converter methods. |
| `KeyGestureValueSerializer` | class | Writes a key gesture as text. | Standard serializer methods. |
| `MouseActionConverter` | class | Reads a mouse action name. | Standard converter methods. |
| `MouseActionValueSerializer` | class | Writes a mouse action as text. | Standard serializer methods. |
| `MouseGestureConverter` | class | Reads text such as `Ctrl+LeftClick`. | Standard converter methods. |
| `MouseGestureValueSerializer` | class | Writes a mouse gesture as text. | Standard serializer methods. |
| `InputScopeConverter` | class | Reads an input scope from text. | Standard converter methods. |
| `InputScopeNameConverter` | class | Reads one input scope name from text. | Standard converter methods. |
