# MessageBox

[Docs](../README.md) > [Controls](README.md) > MessageBox

**In one line:** a `MessageBox` shows a short message and waits for the user to choose a button.

It is a good fit for a short, plain question or warning.

## Show a message

```csharp
MessageBox.Show("Your file was saved.");
```

> [!IMPORTANT]
> **Limit: fixed look and button text.** You cannot change either one. For that, write a [dialog window](window.md#ask-a-question-and-wait-for-the-answer) of your own.

## Ask yes or no

```csharp
var answer = MessageBox.Show(
    this,
    "Delete this note?",
    "Notes",
    MessageBoxButton.YesNo,
    MessageBoxImage.Warning,
    MessageBoxResult.No);

if (answer == MessageBoxResult.Yes)
{
    DeleteNote();
}
```

The first argument is the owner window. The last argument is the button chosen by default.

![A message box with its caption "Notes", warning icon, message text "Delete this note?" and Yes and No buttons labeled. The No button is chosen by default.](../images/controls/message-box-parts.jpg)

## Choose buttons and pictures

| Parameter | Values |
| --- | --- |
| `MessageBoxButton` | `OK`, `OKCancel`, `YesNo`, `YesNoCancel`, `AbortRetryIgnore`, `RetryCancel`, `CancelTryContinue`. |
| `MessageBoxImage` | `None`, `Information`, `Warning`, `Question`, `Error`. |

`Show` returns a `MessageBoxResult`, such as `Yes`, `No` or `Cancel`.

## Show a message from a background thread

> [!NOTE]
> `Show` waits for the user. **Call it on the UI thread.**

From other code, use the dispatcher:

```csharp
await Application.Current.Dispatcher.InvokeAsync(
    static () => MessageBox.Show("Import finished."));
```

For a custom design, or a message that does not block, write your own [Window](window.md).

## Know what each system shows

On the `Portable` backend:

- Windows shows the Windows message box.
- Linux shows a [GTK](../platform/linux.md) dialog. It needs the GTK 3 library.
- macOS shows a native macOS alert.

> [!WARNING]
> **Watch out: no owner on Linux.** On Linux, the message box is not attached to the owner window.

## Go deeper

Type rows: [`MessageBox` and its enums](../reference/system-windows-framework.md#application-and-windows).

### How it works

Every `Show` overload checks its arguments, then picks a presenter in this order:

1. `PresentationRuntime.MessageBoxService`, when one is set.
2. The Windows `MessageBox` function.
3. A GTK message dialog on Linux.

macOS installs its own service. On any other system without a service, `Show` throws.

### Every option

| Parameter | Default | Effect |
| --- | --- | --- |
| `caption` | Empty | The title. |
| `button` | `OK` | The set of buttons. |
| `icon` | `None` | The picture. |
| `defaultResult` | `None` | The focused button. A value not in the set picks the first button. |
| `options` | `None` | `RightAlign`, `RtlReading`, `DefaultDesktopOnly`, `ServiceNotification`. |

Closing the box without a choice returns `OK` for `OK`, `No` for `YesNo` and `Ignore` for `AbortRetryIgnore`. Other sets return `Cancel`.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| An undefined enum value | `InvalidEnumArgumentException`. |
| `owner` is `null` | `ArgumentNullException`. |
| An owner with `ServiceNotification` or `DefaultDesktopOnly` | `ArgumentException`. |
| `text` or `caption` is `null` | Treated as empty. |
| Off the main thread on macOS | `InvalidOperationException`. |
| An owner from another backend on macOS | `InvalidOperationException`. |
| Another system with no service | `PlatformNotSupportedException`. |

### Extend or replace it

Set `PresentationRuntime.MessageBoxService` to your own [`IMessageBoxService`](../reference/rpf-presentation-framework.md#replaceable-services) to draw message boxes yourself, or to answer them in tests.

### Differences from WPF

| System | Behavior |
| --- | --- |
| Windows | With no owner, the active window becomes the owner. |
| Linux | No owner. Button labels are in English. Only `RtlReading` has an effect among the options. |
| macOS | With an owner, the box is a sheet on that window. Button labels are in English. |

### Source

- `src/RPF.PresentationFramework/MessageBox.cs`
- `src/RPF.PresentationFramework/MessageBoxPresenter.cs`
- `src/RPF.Platform/Platforms/macos/MacMessageBox.cs`

## See also

- [Window](window.md)
- [File dialogs](file-dialogs.md)
