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
`PointF`, `Size`, `SizeF`, `Rectangle`, `RectangleF` and `Color`, and JSON data (`SetDataAsJson`) as a class of the library `System.Private.Windows.VirtualJson`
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
is not true, and when both are set the records go to `BinaryFormatter` (below). A predefined format that holds
such a class raises the restricted-type exception internally, so the untyped request returns null. `Clipboard.TryGetData<T>` does not convert
(`autoConvert: false`), and returns false for a blank format.

Reflection-free paths: the writer, the reader and the type table are plain C# over `System.Formats.Nrbf` and `BinaryWriter` with no reflection.
JSON data is serialized and read through `JsonSerializerOptions.Default.GetTypeInfo(typeof(T))`, which needs metadata that the application
supplies (a source generated context in the default options, or reflection when the application enables it); without it the serializer raises its own
`NotSupportedException`, as in WPF.

### Decisions from the System.Private.Windows.Core source

WPF 11 does this work in System.Private.Windows.Core: `WpfNrbfSerializer` (WPF `src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Nrbf/WpfNrbfSerializer.cs`,
lines 24-51) only forwards to `CoreNrbfSerializer`. The Core source compared is the one WPF 11.0.0 builds against (package Microsoft.Private.Winforms
11.0.0-rc.2.26461.115, dotnet/dotnet commit `fb92951eceabe91c5015b35e49acdbc9c867aaf8`); its `src/System.Private.Windows.Core/src/System/Private/Windows` folder
is identical to dotnet/winforms tag `v11.0.0`. Paths below are relative to that folder.

- `Color`. `CoreNrbfSerializer.TryWriteObject` (`Nrbf/CoreNrbfSerializer.cs` lines 19-24) ends with `TryWriteDrawingPrimitivesObject`, which writes
  `Color` (`BinaryFormat/BinaryFormatWriter.cs` lines 726-750) with `WriteColor` (lines 255-276): the `System.Drawing` library as library 2 and the class
  `System.Drawing.Color` as object 1 with the members `name` (string, object 2, or null), `value` (`Int64`), `knownColor` and `state` (`Int16`), read
  from the private fields. `TryGetObject` (lines 26-29) reads it with `TryGetColor` (`Nrbf/SerializationRecordExtensions.cs` lines 222-258), which needs all
  four members and calls the private constructor `Color(long, short, string, KnownColor)`. `Color` is a known type (line 95) and a fully supported
  type (line 162). RPF writes and reads the same records (`NrbfObjectWriter`, `NrbfObjectReader`); it reaches the private fields and constructor with
  `UnsafeAccessor` (`ColorFields`), which needs no reflection and works with Native AOT. The Core writer gives the name string the object id 2,
  which is also the id of the library, so the decoder of the runtime (`System.Formats.Nrbf`) refuses a color that has its own name (`Color.FromName` with
  a name that is not a known color) with a `SerializationException` (duplicate record id). RPF writes the same bytes, so other WPF 11 applications
  read what it writes and it reads what they write; such a color raises that exception when it is read, where WPF returns nothing unless
  `Windows.Clipboard.ThrowExceptionsForGetAPIs` is set (see "Not done" below).
- JSON data read as `object`. `TryGetObjectFromJson` (`Nrbf/SerializationRecordExtensions.cs` lines 570-625) binds the stored type name; when the
  binding is `object` (an untyped `GetData`, or a resolver that answers `object`) it binds the stored name with `Type.GetType` (the assembly qualified
  name, then the full name, lines 599-614) and deserializes into that type. RPF does the same when reflection discovery is on
  (`RuntimeTypeRegistry.ReflectionFallbackEnabled`). With it off (trimmed and Native AOT applications) the type must be registered with
  `RuntimeTypeRegistry.RegisterTypeName`; it is found in the loaded assembly of the stored name, and an unregistered type raises `TypeLoadException`, as
  `Type.GetType` does for a missing type. The JSON metadata comes from `DataObjectJsonResolverRegistry`, as for the typed read.
- `BinaryFormatter`. Reading (`Ole/BinaryFormatUtilities.cs` `TryReadObjectFromStream`, lines 87-255) and writing (`WriteObjectToStream`, lines 33-77)
  use `BinaryFormatter` only when the records are not a known type, `System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization` is not false
  (`FeatureSwitches.cs` lines 21-25), `Windows.ClipboardDragDrop.EnableUnsafeBinaryFormatterSerialization` is true (`CoreAppContextSwitches.cs` lines
  85-89) and the format is not predefined (a predefined format raises the restricted-type exception). Reading sets a binder that lets the untyped methods
  bind any type and limits typed requests to the resolver, and `FormatterAssemblyStyle.Simple`. RPF makes the same checks and then calls the
  `BinaryFormatter` of the process by name (`BinaryFormatterBridge`, only with reflection discovery on). The runtime's own `BinaryFormatter` raises
  `PlatformNotSupportedException` ("BinaryFormatter serialization and deserialization have been removed."), and so does RPF with reflection discovery off;
  an application that references the unsupported `System.Runtime.Serialization.Formatters` compatibility package gets a working formatter, as in WPF.
- Writing for another process. `SaveDataToHGLOBAL` (`Ole/Composition.ManagedToNativeAdapter.cs` lines 278-301) serializes an object only for the
  `PersistentObject` format or a serializable type (`ISerializable` or `Type.IsSerializable`), and fails the request otherwise. `GetDataHere` (lines
  100-160) catches the `NotSupportedException` of a disabled or missing `BinaryFormatter` and writes that exception in place of the object, so that the
  reader receives a `NotSupportedException` with the reason. `DataObjectSerialization` does the same: `TryEncode` returns the serialized exception,
  `Encode` raises `NotSupportedException` with `DV_E_TYMED` for an object that is not serializable, and the restricted-type exception for a predefined
  format.
- `SetData(object)` stores an `ISerializable` value also under `PersistentObject` when that format has no data (`Ole/DataStore.cs` lines 118-128).
- `IComDataObject.SetData` with media other than global memory. `ManagedToNativeAdapter.SetData` (`Ole/Composition.ManagedToNativeAdapter.cs` lines
  203-232) checks the pointers, and while the data object is in the drag loop of the shell (or for a drag helper format) stores any medium as a
  `DragDropFormat`, which refreshes the medium that the format holds; it answers `E_NOTIMPL` otherwise. `DragDropFormat` (`Ole/DragDropFormat.cs` lines
  23-135) copies a medium that the caller keeps: global memory, files, metafiles and GDI handles with `OleDuplicateData` (an empty medium when that
  fails), streams and storages by adding a reference, and it releases the medium with `ReleaseStgMedium` when it is replaced, disposed or finalized.
  `GetData` (lines 41-98) answers, in the drag loop, an empty medium with `S_OK` for a format that the data object does not have and a copy of a stored
  medium whatever medium is asked for. RPF does this in `DataObject` (the managed `IComDataObject`, `DataObjectMedium`) and in the Windows data object of
  a drag source (`ManagedDataObject`). Global memory set on a `DataObject` is still read into its value (text, file list or bytes); on Linux and macOS a
  handle medium cannot be duplicated, so a copy of it is empty, while streams and storages are kept.
- The wrapped data object of another process (`DataObject(IComDataObject)`, RPF `NativeDropDataObject`) ignores the managed `SetData` methods
  (`Ole/Composition.NativeToManagedAdapter.cs` lines 731-734), after WPF's own null checks of the value (`dataobject.cs` lines 223-253). RPF no longer
  forwards these values to the source of the drag.

Not done: reading the data of another process does not swallow exceptions as WPF does unless `Windows.Clipboard.ThrowExceptionsForGetAPIs` is set;
RPF raises them.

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
