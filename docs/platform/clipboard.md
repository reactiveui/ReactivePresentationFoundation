# Clipboard

[Docs](../README.md) > [Platforms](README.md) > Clipboard

**In one line:** use the `Clipboard` class to copy data so that the user can paste it later.

The clipboard is shared by all the programs on the computer. What your app copies can be pasted into another app, and the other way around.

## Copy and paste text

```csharp
Clipboard.SetText("Hello");

if (Clipboard.ContainsText())
{
    string text = Clipboard.GetText();
}
```

> [!NOTE]
> **Use the UI thread.** Call the clipboard from it.

`TextBox` and `RichTextBox` already support copy, cut and paste. On Linux, what they copy is lost when your app closes.

## Copy images and files

```csharp
Clipboard.SetImage(bitmapSource);
var image = Clipboard.GetImage();

var files = new System.Collections.Specialized.StringCollection { "/home/sam/notes.txt" };
Clipboard.SetFileDropList(files);
```

`GetImage` returns `null` when there is no image. `SetFileDropList` rejects an empty list.

## Offer several formats at once

Different apps understand different things, so you can copy the same content in more than one form. Each form has a **data format**, which is a name such as plain text or HTML. A **data object** holds them all, and the app that pastes picks the best one it understands.

```csharp
var data = new DataObject();
data.SetData(DataFormats.UnicodeText, "Bold words");
data.SetData(DataFormats.Html, htmlText);
Clipboard.SetDataObject(data, copy: !OperatingSystem.IsLinux());
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    app(["Your app copies"]):::neutral
    data(["One data object"]):::model
    text(["Plain text format"]):::view
    html(["HTML format"]):::view
    paste(["The other app picks the best format it understands"]):::neutral
    app --> data
    data --> text
    data --> html
    text --> paste
    html --> paste
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

`copy: true` asks for the data to stay after your app closes.

> [!IMPORTANT]
> **Limit: `copy: true` and `Flush` throw on Linux.** The portable backend throws `PlatformNotSupportedException`. Pass `copy: false` there, and expect the data to be lost when your app closes.

> [!IMPORTANT]
> **Limit: copy after user input on Linux.** Copy from a key press or a click. A copy before any input throws `InvalidOperationException`.

The HTML format needs the `CF_HTML` header that Windows defines. Use it when you produce HTML yourself.

## Choose a format

Use `UnicodeText`, `Html`, `FileDrop`, images or your own format. `DataFormats` also lists formats for old Windows programs, such as `Dif`, `SymbolicLink` and `PenData`. RPF has them because WPF does. New code does not need them.

## Copy your own data

Give your data its own format name and send it as JSON.

> [!WARNING]
> **Watch out: passing whole objects to `SetData` is the old way.** It relied on `BinaryFormatter`, which .NET no longer includes. Use `SetDataAsJson` and `TryGetData` instead.

```csharp
using System.Text.Json.Serialization;

public sealed record Note(string Title, string Body);

[JsonSerializable(typeof(Note))]
internal partial class NoteJsonContext : JsonSerializerContext;
```

Register the context once at startup. Then RPF needs no [reflection](native-aot-and-trimming.md).

```csharp
RPF.DataObjectJsonResolverRegistry.Register(NoteJsonContext.Default);
```

```csharp
Clipboard.SetDataAsJson("Notes.Note", new Note("Shopping", "Milk"));

if (Clipboard.TryGetData<Note>("Notes.Note", out var note))
{
    Title = note.Title;
}
```

`DataObjectJsonResolverRegistry` only exists on the portable backend. Wrap the registration in `#if RPF_PORTABLE`.

## What each system does

Each operating system has its own names for formats. The portable backend translates for you, as this table shows.

| Data | Linux (Wayland) | Windows | macOS |
| --- | --- | --- | --- |
| Files | `text/uri-list` | `CF_HDROP` | File URLs |
| Image | `image/png` | PNG and bitmap | PNG |
| Rich text | `text/rtf` | Rich Text Format | RTF |
| HTML | `text/html` | HTML Format | HTML |
| Your format | Shared with other apps when the name contains `/` | Registered format | Pasteboard type |

Two windows of your app can always share every format.

RPF reads every format from your data object as soon as you copy. On Windows, it builds each system format only when another app asks for it.

On Windows, `DataFormats.GetDataFormat` uses the system clipboard registry. Two processes that register the same name get the same numeric ID. Use the name when saving a format across sessions.

With `WindowsWpf`, Microsoft's clipboard code is used instead.

## Find the member you need

| Member | What it does |
| --- | --- |
| `SetText`, `GetText`, `ContainsText` | Plain text. |
| `SetImage`, `GetImage`, `ContainsImage` | Images. |
| `SetFileDropList`, `GetFileDropList` | File paths. |
| `SetDataObject`, `GetDataObject` | Several formats. |
| `SetDataAsJson<T>`, `TryGetData<T>` | Your own types. |
| `Clear`, `Flush` | Empty the clipboard, or keep its data after exit. |

## Limits

- On Linux you need a compositor that offers `wl_data_device_manager`. See [Linux](linux.md).
- On portable Windows and macOS, sharing with other apps is newer than copying inside your app. Test with the apps your users use.
- A Windows app on a thread that is not single-threaded apartment (STA) gets a simpler clipboard instead of an exception.

## Go deeper

### How it works

On `Portable`, `Clipboard` forwards to an `IClipboardBackend`. The startup code installs `PlatformClipboardBackend` as `Clipboard.Backend`.

1. `SetDataObject` reads every native format from your data object at once.
2. It encodes them into one packet and gives it to the window backend.
3. `GetDataObject` returns your own object while your app still owns the clipboard.
4. Otherwise it decodes the packet into a new `DataObject`.

The member rows are in [System.Windows core types](../reference/system-windows-core.md).

### Every option

| Member | Behavior |
| --- | --- |
| `SetDataObject(data)` | Same as `copy: false`. |
| `SetText`, `SetData`, `SetImage` | Publish with `copy: false`. |
| `IsCurrent(data)` | Tells whether `data` is what your app last put on the clipboard. |
| `Flush` | Publishes the last object again with `copy: true`. Does nothing if your app put nothing there. |

A value is sent as follows. Text goes as UTF-8, `byte[]` and readable streams as bytes, and a `BitmapSource` as its encoded bytes. Other values go through the data object serializer.

### Exceptions and edge cases

| Call or condition | Result |
| --- | --- |
| `SetText(null)`, `SetDataObject(null)` | `ArgumentNullException`. |
| `SetData` with a blank format name | `ArgumentException`. |
| `GetText` when there is no text | An empty string, not `null`. |
| `copy: true` or `Flush` on Linux | `PlatformNotSupportedException`. |
| Copy or `Clear` on Linux before any key press or click | `InvalidOperationException`. |
| The operating system call fails | `InvalidOperationException` with the native status. |
| No backend is installed | `InvalidOperationException`. |
| Image bytes that cannot be decoded | You get the raw bytes. `GetImage` then decodes them and can throw. |

At most 1,024 formats are sent. Extra formats are dropped without an error.

### Performance

Every format is encoded when you copy, including large images. Put only the formats you need on the data object.

### Extend or replace it

Set `Clipboard.Backend` to your own `IClipboardBackend` to replace the system clipboard, for example in a test.

`TryGetData<T>` has an overload that takes a type resolver. Register JSON metadata with `RPF.DataObjectJsonResolverRegistry`. Without metadata, RPF uses reflection where the runtime allows it, and otherwise throws `NotSupportedException`.

### Differences from WPF

- Linux cannot keep data after your app exits.
- macOS ignores the `copy` value.
- A custom format reaches other Linux apps only when its name contains `/`.

### Source

- `src/RPF.PresentationFramework/Clipboard.cs`
- `src/RPF.PresentationCore/Clipboard.Parity.cs`
- `src/RPF.Platform/PlatformClipboardBackend.cs`
- `src/RPF.Platform.Linux/WaylandNativeWindowBackend.cs`

## See also

- [Drag and drop](drag-and-drop.md)
- [Rich text and documents](../documents/README.md)
