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

Custom objects: WPF serialises them with `BinaryFormatter`, which .NET removed. RPF stores a custom object in the data object by reference
(`SetData("name", obj)` or `SetData(obj)`, named by the type's full name) and the object is returned to the same process as long as the
clipboard still holds that data object. Another process receives a format only when its value is a string (UTF-8), a `byte[]` or a
readable `Stream`; those arrive as `byte[]` (text formats as `string`). Any other object is not transferred (this includes `SetDataAsJson` values, which stay
in the process that set them); send structured data as a string or as bytes yourself.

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

On a single-threaded apartment thread the clipboard is the OLE clipboard, as in WPF: `SetDataObject` places a managed `IDataObject` with `OleSetClipboard` (formats are rendered when another process asks; with `copy: true` `OleFlushClipboard` renders them at once), `Flush` calls `OleFlushClipboard`, `Clear` clears it, `IsCurrent` uses `OleIsCurrentClipboard`, and reads use `OleGetClipboard`. A call that fails with `CLIPBRD_E_CANT_OPEN` is retried 10 times 100 ms apart; these constants are WPF's as remembered and could not be checked against the upstream source on disk. Deviation: WPF throws `ThreadStateException` on a multi-threaded apartment thread; RPF falls back to the Win32 clipboard (`OpenClipboard` and `SetClipboardData`) there. Formats added: `FileGroupDescriptorW` with `FileContents` by index (stream or global memory), `Shell IDList Array`, `CF_ENHMETAFILE` (`EnhancedMetafile`) and `CF_METAFILEPICT` (`MetaFilePict`, stored as mapping mode, width and height as little-endian 32-bit integers, then the bits), and bitmaps as `CF_DIBV5` (straight alpha), `CF_DIB`, `PNG` and the encoded bytes. See [drag and drop](drag-and-drop.md) for the record names.

Between windows of the same application nothing is lost: Wayland and macOS also carry the whole packet under a private type.

The payload encoders and decoders (`ClipboardFileList`, `ClipboardHtml`, `ClipboardDib` in `RPF.Platform.Input`) are platform neutral and
unit-tested on Linux. The Windows and macOS code that calls the operating system was compiled (macOS against the macOS binding reference
assembly) but not run.

Verified on Linux. Not verified on Windows or macOS.
