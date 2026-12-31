# Text input and IME

[Docs](../README.md) > [Platforms](README.md) > Text input and IME

**In one line:** watch, filter and guide what users type, including languages that need an input method editor.

A `TextBox` already handles typing, so you only need this page to check or guide what users type.

Languages such as Japanese and Chinese have far more characters than a keyboard has keys. Users type them with an **input method editor (IME)**, which turns several key presses into the character or word they want. The unfinished text, while they are still choosing, is called a **composition**.

## Watch typed text

`PreviewTextInput` is raised just before typed text goes into the control. If you set `Handled` to `true`, the text never arrives. This example lets only digits through.

```xml
<TextBox x:Name="NumberBox" />
```

> [!IMPORTANT]
> **Limit: add `PreviewTextInput` handlers in C#.** The portable XAML compiler does not accept it yet.

```csharp
public MainWindow()
{
    InitializeComponent();
    NumberBox.PreviewTextInput += DigitsOnly_PreviewTextInput;
}

private void DigitsOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
{
    foreach (var character in e.Text)
    {
        if (!char.IsAsciiDigit(character))
        {
            e.Handled = true;
            return;
        }
    }
}
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    type(["1. The user types, with or without an IME"]):::neutral
    preview(["2. PreviewTextInput is raised"]):::model
    handled{"Did your handler set Handled?"}:::neutral
    type --> preview
    preview --> handled
    handled -->|"yes"| stop(["The text never arrives"]):::view
    handled -->|"no"| input(["TextInput is raised and the text arrives"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Use this event rather than `KeyDown`. `KeyDown` reports keys, not the characters they make.

> [!WARNING]
> **Watch out: pasting does not raise `PreviewTextInput`.** Filtering typed text is not enough. Check the final value in your view model too. See [Validation](../data/validation.md).

This example observes the text typed into the box:

```csharp
using ReactiveUI.Primitives;

IDisposable typed = NumberBox.ObserveTextInput()
    .Subscribe(static e => Console.WriteLine(e.Text));
Closed += (_, _) => typed.Dispose();
```

## Type a character by its number

Users can hold Alt and type a number on the number pad to enter a character. In a `Portable` app, this is on by default only on Windows. To turn it on for Linux or macOS, set this when your app starts:

```csharp
#if RPF_PORTABLE
RPF.Presentation.TextInputReports.IsAltNumpadEnabled = true;
#endif
```

## Hint what the text is

An **input scope** tells an on-screen keyboard or IME what kind of text you expect. A keyboard can then offer number keys, or the `@` sign for an email address.

> [!NOTE]
> **An input scope is only a hint.** It does not check or filter the text.

```xml
<TextBox InputScope="EmailSmtpAddress" />
<TextBox InputScope="Number" />
```

## Control the input method

> [!IMPORTANT]
> **Limit: set `InputMethod` properties in C#.** The portable XAML compiler does not accept them yet.

```csharp
InputMethod.SetIsInputMethodEnabled(CodeBox, false);
InputMethod.SetPreferredImeState(NameBox, InputMethodState.On);
```

`PasswordBox` turns the input method off.

> [!WARNING]
> **Watch out: `PreferredImeState="Off"` differs from WPF.** On the portable backend, it disables the input method for that control. WPF only closes it, and the user can open it again.

## Choose a keyboard language

`InputLanguageManager` reports the keyboard layouts and which one is in use. This example observes a change of language.

```csharp
var current = InputLanguageManager.Current.CurrentInputLanguage;

IDisposable languages = InputLanguageManager.Current.ObserveInputLanguageChanged()
    .Subscribe(static e => Console.WriteLine(e.NewLanguage));
Closed += (_, _) => languages.Dispose();
```

To ask for a layout for one control:

```csharp
InputLanguageManager.SetInputLanguage(NameBox, new CultureInfo("ja-JP"));
```

| System | Reading layouts | Setting the language |
| --- | --- | --- |
| Windows | Yes. | Yes. |
| Linux (Wayland) | Yes. | No. The system owns the layout. |
| macOS | Yes. | Selects a matching input source when there is one. |

## Input methods on each system

| System | What RPF uses | Notes |
| --- | --- | --- |
| Windows, `WindowsWpf` | Microsoft's WPF text services. | Full Windows behavior. |
| Windows, portable | IMM32, the older Windows IME interface. | Some input tools use only the newer Text Services Framework. You can turn it on. |
| Linux | The [compositor's](linux.md) Wayland text input, or IBus. | Composition shows as one dotted underline on Wayland. |
| macOS | The macOS text input system. | Early support. Test it on your Mac. |

### Turn on Text Services Framework on Windows

Windows has two interfaces for input methods: the older IMM32 and the newer Text Services Framework. The portable backend uses IMM32 unless you set this switch when your app starts. If the newer one cannot start, RPF stays with IMM32.

```csharp
AppContext.SetSwitch("RPF.Platform.UseTextServicesFramework", true);
```

### Reconvert a selection

With TSF active, a focused, editable `TextBox` or `RichTextBox` routes `ApplicationCommands.CorrectionList` to the text service. Call `CanExecute(null, editor)` to check availability. Call `Execute(null, editor)` to ask the service to reconvert the current selection. Availability depends on the active input method and the selected text.

A custom RPF window host can implement `ITextInputWindowHost.ReconvertSelection`. Pass `false` to query availability and `true` to request reconversion. The default implementation returns `false`.

TSF clauses can specify a solid, dotted, dashed or wavy underline. The line uses the clause color or the text foreground. RPF hosts can set `ImePreeditRun.UnderlineArgb` to a packed `0xAARRGGBB` value and `BoldUnderline` to request a heavier stroke.

### Choose IBus on Linux

IBus is a common Linux input method service. RPF uses it when the compositor has no text input support, or when you ask for it.

```sh
RPF_IM_MODULE=ibus ./MyApp
```

`RPF_IM_MODULE=wayland` forces the compositor's input method. `GTK_IM_MODULE=ibus` also selects IBus.

## Limits

- Line colors and underline styles depend on the input service. Speech and handwriting are unsupported.
- On Linux, `InputMethod` can read only whether an input method is open, not its conversion or sentence mode.
- The settings and word registration screens of an IME cannot be shown on Linux or macOS.
- IME behavior differs between tools. Test with the ones your users use.

## Go deeper

### How it works

Typed text and IME text both reach a control as text composition events.

1. The window layer receives a key or input method message.
2. `PreviewTextInput` is raised on the focused element, then `TextInput`.
3. For composition, `ImeCompositionRouter` turns each update and commit into those events.
4. `TextBox` shows the unfinished text in place and replaces it when the composition ends.

`InputMethod` settings are attached properties. They are listed in [System.Windows.Input](../reference/system-windows-input.md).

### Every option

| Property on `InputMethod` | Effect |
| --- | --- |
| `IsInputMethodSuspended` | Pauses the input method for an element. |
| `PreferredImeConversionMode`, `PreferredImeSentenceMode` | The mode you would like on focus. |
| `ImeState` on `InputMethod.Current` | Reads or sets whether the input method is open. |

Each `InputMethod.Current` belongs to one thread.

### Exceptions and edge cases

| Condition | Result |
| --- | --- |
| The box is read-only or disabled | No composition starts in it. |
| A composition is in progress and your code completes it from its own event handler | Completion waits until the current notification ends. |
| An event handler causes another input method message | The nested message is ignored. |

### Extend or replace it

| Setting | Effect |
| --- | --- |
| `RPF.Platform.UseTextServicesFramework` | `AppContext` switch. Uses TSF on portable Windows. |
| `RPF_IM_MODULE` | `ibus` or `wayland` on Linux. It wins over `GTK_IM_MODULE`. |

### Differences from WPF

- `PreferredImeState="Off"` disables the input method instead of closing it.
- On Wayland, you cannot set the keyboard layout.
- Linux reports only whether an input method is open.

### Source

- `src/RPF.PresentationCore/Input/InputMethod.cs`
- `src/RPF.PresentationFramework/ImeCompositionRouter.cs` and `TextBox.Ime.cs`
- `src/RPF.Platform/WindowInputDispatcher.TextInput.cs`
- `src/RPF.Platform.Linux/IBus/LinuxInputMethodChoice.cs`

## See also

- [Input](../fundamentals/input.md)
- [TextBox](../controls/text-box.md)
