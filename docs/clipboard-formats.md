# Clipboard formats, DataObject conversions and platform backends

`DataObject` stores values in memory by format name. `Clipboard` publishes a data object through the installed `IClipboardBackend`
(`PlatformClipboardBackend` on a desktop).

## Automatic conversion (`DataObject`)

`GetData(format, autoConvert)`, `GetDataPresent(format, autoConvert)` and `GetFormats(autoConvert)` use these groups. A value stored with
`autoConvert: true` answers to every format of its group; a value stored with `false`, and every call with `autoConvert: false`, answers to
its own format only.

| Group | Formats |
| --- | --- |
| Text | `StringFormat` (`System.String`), `UnicodeText`, `Text` |
| File list | `FileDrop`, `FileNameW`, `FileName` |
| Image | `Bitmap`, `System.Windows.Media.Imaging.BitmapSource` |

A file name read from a file list is its first path; a file list read from a file name is that one path. `Rtf`, `Html`,
`CommaSeparatedValue` and `Xaml` are not converted into each other or into text. The OLE conversions Windows adds on its own clipboard
(`OemText`, `Locale`, `Dib`, `DibV5`, `Palette`, `EnhancedMetafile`) are made by the operating system: RPF does not synthesise them in the
data object, and the Windows backend neither writes nor reads `OemText`/`Locale`. Reading `CF_DIBV5`/`CF_DIB` is covered below.

`SetImage` stores the `BitmapSource` itself (WPF does the same); `GetImage` also decodes `Bitmap` values stored as encoded bytes or as a
stream. `SetFileDropList` rejects an empty list. `SetAudio` copies a stream into bytes. `SetText(text, format)` stores under the format
without conversion and rejects values outside `TextDataFormat` with `InvalidEnumArgumentException`. `ContainsFileDropList` and
`ContainsImage` test the format without conversion, as WPF does.

Serialized .NET objects: WPF 11 writes them as the persistent object format: the identifier `FD9EA796-3B13-4370-A679-56106BB288FB` followed by
.NET remoting binary records (MS-NRBF, what `BinaryFormatter` wrote), without `BinaryFormatter`, for a fixed set of types: `string`, the
primitives (as their `System.X` class with `m_value`), `decimal`, `DateTime`, `TimeSpan`, `nint`, `nuint`, arrays of primitives and `string[]`,
`List<T>` of primitives and `string`, `ArrayList` and `Hashtable` of primitives and strings, `NotSupportedException` (message only), `Point`,
`PointF`, `Size`, `SizeF`, `Rectangle` and `RectangleF`, and JSON data (`SetDataAsJson`) as a class of the library `System.Private.Windows.VirtualJson`
with the UTF-8 JSON bytes and the assembly qualified name of the type. RPF writes and reads exactly these (`NrbfRecordWriter`, `NrbfObjectWriter`,
`NrbfObjectReader` with `System.Formats.Nrbf`), so other WPF 11 and WinForms 11 applications read them. They cross the process boundary on every
platform as records of bytes; `RPF.Presentation.DataObjectSerialization` (additive public API) is how a platform backend encodes and decodes them.

A serialized object is read only when a consumer asks: `GetDataPresent` and `GetFormats` never read it, `GetData` (untyped) and `TryGetData<T>` do.
The typed requests follow WPF: a text or file format must be asked with `string` or `string[]` (`NotSupportedException` otherwise), an
object, interface or abstract type needs a resolver for a format that is not predefined, a type that is not the stored type or what the resolver
binds to is refused, and a stored class that only `BinaryFormatter` reads raises `NotSupportedException` with WPF's messages: the typed API
without a resolver names `TryGetData<T>` with a resolver; with a resolver, or untyped, the messages are "BinaryFormatter serialization and
deserialization are disabled within this application" when `System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization` is false,
"BinaryFormatter is not supported in clipboard or drag-and-drop operations." when `Windows.ClipboardDragDrop.EnableUnsafeBinaryFormatterSerialization`
is not true, and when both are set the same message as the first one, because RPF has no `BinaryFormatter` package. A predefined format that holds
such a class raises the restricted-type exception internally, so the untyped request returns null. `Clipboard.TryGetData<T>` does not convert
(`autoConvert: false`), and returns false for a blank format.

Reflection-free paths: the writer, the reader and the type table are plain C# over `System.Formats.Nrbf` and `BinaryWriter` with no reflection.
JSON data is serialized and read through `JsonSerializerOptions.Default.GetTypeInfo(typeof(T))`, which needs metadata that the application
supplies (a source generated context in the default options, or reflection when the application enables it); without it the serializer raises its own
`NotSupportedException`, as in WPF. Not supported (and not claimed): `Color`, `BinaryFormatter` payloads, and reading JSON data as `object`
(WPF binds the stored type name with `Type.GetType`, which is not trim safe; RPF returns nothing). In the WPF 11 source that was available for comparison, `WpfNrbfSerializer` only forwards to the serializer of System.Private.Windows.Core, which adds the `Point`, `PointF`, `Size`, `SizeF`, `Rectangle` and `RectangleF` readers at the WPF level and has no `Color` entry; the Core library itself, the `BinaryFormatter` package (an unsupported opt-in that needs two process switches) and the code of `IComDataObject.SetData` for media other than global memory were not available. These three cases are therefore neither implemented nor claimed, and only a comparison with the Core source or a Windows run of WPF 11 can decide whether they exist. Not done: `SetData(object)` does not also store a
`PersistentObject` entry for `ISerializable` values, and an object that is not of a supported type stays in the process (WPF raises `NotSupportedException`
when it renders such an object for the system).

## Events

`Copy` and `Cut` of `RichTextBox` and `TextBox` raise `DataObject.SettingData` for each format and then `DataObject.Copying`; `Paste`
raises `DataObject.Pasting` (see `rich-text-formats.md` for the paste order). Cancelling the command stops it: nothing reaches the
clipboard, nothing is inserted, and a cut keeps the text.

## Clipboard

`Clipboard.SetDataObject(data, copy)` publishes a `DataObject` as it is (other `IDataObject` values are copied) and remembers it;
`Clipboard.IsCurrent(data)` is true while the clipboard still holds it; `Clear` forgets it; `Flush` publishes it again with persistence.
`SetImage`/`GetImage` carry a `BitmapSource`; `SetFileDropList`/`GetFileDropList`/`ContainsFileDropList` carry file lists.

## Platform backends

`PlatformClipboardBackend` turns a data object into named byte records (`UnicodeText`, `Text`, `Rich Text Format`, `HTML Format`, `Csv`,
`Xaml` as UTF-8; `Bitmap` as the encoded image from the registered image service, decoded on read through the same service; `FileDrop` as
UTF-8 paths each followed by NUL; custom names as bytes) and hands the packet to the platform code. Rendering is eager on every
platform except Windows: the bytes are produced when `SetDataObject` is called. Windows renders on request (see below). `copy: true` matters only where a
clipboard manager must keep the content after the process exits (Wayland).

| Format | Wayland | Windows | macOS |
| --- | --- | --- | --- |
| File list | `text/uri-list` (RFC 2483, percent-encoded `file://`, CRLF) and `x-special/gnome-copied-files` | `CF_HDROP` (`DROPFILES`, wide names) | `public.file-url` items (`NSPasteboard.WriteObjects` of `NSUrl`) |
| Image | `image/png` (or the type of the bytes) and the private encoded type | PNG, `CF_DIB` and the private encoded type; read prefers `CF_DIBV5`, then `CF_DIB` | `public.png` and the private encoded type; read falls back to TIFF, converted to PNG by `NSBitmapImageRep` |
| RTF | `text/rtf` | registered `Rich Text Format` | `NSPasteboardTypeRTF` |
| HTML | `text/html` | registered `HTML Format` with the CF_HTML header written (byte offsets); read honours the offsets, then the fragment comments | `NSPasteboardTypeHTML` |
| Custom | the name when it contains a `/` (as a MIME type), else only inside the private packet | registered format of that name | pasteboard type of that name |

### Windows clipboard (OLE)

On a single-threaded apartment thread the clipboard is the OLE clipboard, as in WPF: `SetDataObject` places a managed `IDataObject` with `OleSetClipboard` (formats are rendered when another process asks; with `copy: true` `OleFlushClipboard` renders them at once), `Flush` calls `OleFlushClipboard`, `Clear` clears it, `IsCurrent` uses `OleIsCurrentClipboard`, and reads use `OleGetClipboard`. `OleSetClipboard`, `OleGetClipboard` and `OleFlushClipboard` are retried after any failed `HRESULT` (not only `CLIPBRD_E_CANT_OPEN`), 10 times with 100 ms between attempts (the first attempt plus 10 retries), as in the clipboard code of WPF 11 (checked against the v11.0.0 source); the flush runs only for `copy: true`. Deviation: WPF throws `ThreadStateException` on a multi-threaded apartment thread; RPF falls back to the Win32 clipboard (`OpenClipboard` and `SetClipboardData`) there. Formats added: `FileGroupDescriptorW` with `FileContents` by index (stream or global memory), `Shell IDList Array`, `CF_ENHMETAFILE` (`EnhancedMetafile`) and `CF_METAFILEPICT` (`MetaFilePict`, stored as mapping mode, width and height as little-endian 32-bit integers, then the bits), and bitmaps as `CF_DIBV5` (straight alpha), `CF_DIB`, `PNG` and the encoded bytes. See [drag and drop](drag-and-drop.md) for the record names.

Between windows of the same application nothing is lost: Wayland and macOS also carry the whole packet under a private type.

The payload encoders and decoders (`ClipboardFileList`, `ClipboardHtml`, `ClipboardDib` in `RPF.Platform.Input`) are platform neutral and
unit-tested on Linux. The Windows and macOS code that calls the operating system was compiled (macOS against the macOS binding reference
assembly) but not run.

Verified on Linux. Not verified on Windows or macOS.
