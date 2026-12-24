# PasswordBox

[Docs](../README.md) > [Controls](README.md) > PasswordBox

**In one line:** a `PasswordBox` lets the user type a secret and shows a dot for each character.

It is the standard WPF control for this.

## Show a password box

```xml
<StackPanel>
    <PasswordBox x:Name="SecretBox" />
    <Button x:Name="SignInButton" Content="Sign in" Click="OnSignIn" />
    <TextBlock x:Name="StatusText" />
</StackPanel>
```

```csharp
private void OnSignIn(object sender, RoutedEventArgs e)
{
    string password = SecretBox.Password;
    StatusText.Text = password.Length == 0 ? "Type a password" : "Signing in";
    SecretBox.Clear();
}
```

![A PasswordBox showing eight dots, beside a TextBox showing the same eight characters as the word "sunshine".](../images/controls/password-box-masking.jpg)

> [!NOTE]
> **Keep the secret briefly.** A `string` stays in memory until .NET collects it, so read the password only when you need it. Never write it to a log.

Read the secret through `Password`. The older `SecurePassword` member returns a `SecureString`. Microsoft advises against `SecureString` in new .NET code, because it does not reliably protect the text. RPF supports it because WPF has it.

## Pass the password to your code

> [!WARNING]
> **Watch out: no binding.** `Password` does not support a binding. This is deliberate, and WPF does the same. Pass the value from code, as above.

## React while the user types

```xml
<PasswordBox x:Name="NewSecretBox" PasswordChanged="OnSecretChanged" MaxLength="64" />
```

```csharp
private void OnSecretChanged(object sender, RoutedEventArgs e) =>
    StatusText.Text = NewSecretBox.Password.Length < 8 ? "Use at least 8 characters" : string.Empty;
```

## Change the mask character

The mask character is the symbol shown in place of each typed character.

```xml
<PasswordBox PasswordChar="*" />
```

## Members you use most

| Member | What it does |
| --- | --- |
| `Password` | The typed secret as a `string`. |
| `SecurePassword` | The secret as a `SecureString`. For existing code only. |
| `PasswordChanged` | Raised when the secret changes. |
| `PasswordChar` | The mask character. |
| `MaxLength` | The longest input. Zero means no limit. |
| `Clear()`, `Paste()`, `SelectAll()` | Editing actions. |

The box does not allow Cut or Copy.

## Observe the password box reactively

This example turns the button on only when the box has text.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable changes = SecretBox.ObservePasswordChanged()
    .Subscribe(_ => SignInButton.IsEnabled = SecretBox.Password.Length > 0);
Closed += (_, _) => changes.Dispose();
```

`ObservePasswordChar()` and `ObserveMaxLength()` watch those properties.

## Go deeper

Type row: [`PasswordBox` in the reference](../reference/system-windows-controls.md#text-and-spelling).

### How it works

The box keeps the secret in its own `char` array, not in a `string`. It clears old characters when the array grows or the text gets shorter. It draws one mask character for each `char`.

The Aero2 template is a border around a `ScrollViewer` named `PART_ContentHost`. Triggers style the pointer-over, keyboard focus and disabled looks. There are no visual states.

`PasswordChanged` is a bubbling routed event. It fires only when the characters really change. Setting `Password` moves the caret to the end.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `PasswordChar` | `char` | `●` | The mask. |
| `MaxLength` | `int` | `0` | Limits typing and pasting. Code that sets `Password` can exceed it. |
| `CaretBrush` | `Brush` | `null` | `null` uses `Foreground`. |
| `SelectionBrush` | `Brush` | `#4682E6` | Selection background. |
| `SelectionTextBrush` | `Brush` | White | Selected mask characters. |
| `SelectionOpacity` | `double` | `0.4` | 0 to 1. |
| `IsInactiveSelectionHighlightEnabled` | `bool` | `false` | Shows the selection without focus. |
| `IsSelectionActive` | `bool` | `false` | Read-only. `true` with keyboard focus. |

The caret, selection and delete keys of a text box work. Ctrl+Insert and Shift+Delete do nothing. Shift+Insert pastes. Pasted control characters are dropped. The input method editor is turned off.

The automation peer reports an `Edit` control marked as a password. Its value reads as empty, and a client can set it.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `MaxLength` below zero | `ArgumentException`. |
| `SelectionOpacity` outside 0 to 1 | `ArgumentException`. |
| `Password` longer than 65,536 characters | `ArgumentOutOfRangeException`. |
| `Password` set to `null` | The box is cleared. |
| Typing or pasting past the limit | The extra text is dropped. |

### Threading

`Password`, `SecurePassword` and the editing methods need the UI thread.

### Performance

Each read of `Password` makes a new `string`. Each read of `SecurePassword` makes a new `SecureString`, which you dispose.

### Extend or replace it

`PasswordBox` is sealed. In your own template, name a `ScrollViewer` or a `Decorator` `PART_ContentHost`. Without one, the box draws its text directly on itself.

### Source

- `src/RPF.PresentationFramework/PasswordBox.cs`
- `src/RPF.PresentationFramework/PasswordBox.ContentHost.cs`
- `src/RPF.PresentationFramework/PasswordBuffer.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/TextBoxStyles.cs`

## See also

- [TextBox](text-box.md)
