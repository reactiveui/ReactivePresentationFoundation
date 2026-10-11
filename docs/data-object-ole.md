# DataObject OLE interface

`System.Windows.DataObject` implements `System.Runtime.InteropServices.ComTypes.IDataObject` on every operating system. The members are explicit, as in WPF.

## What works

- `GetData`, `QueryGetData` and `EnumFormatEtc` serve the content aspect through `TYMED_HGLOBAL`. Blocks come from `Marshal.AllocHGlobal`, which exists on Windows, Linux and macOS; the caller frees them with `Marshal.FreeHGlobal`.
- Format identifiers map to names through `DataFormats.GetDataFormat`, so the predefined identifiers (`CF_TEXT` = 1, `CF_UNICODETEXT` = 13, `CF_HDROP` = 15) and registered formats resolve as in the managed API. Automatic conversion between text and Unicode text applies.
- Text, OEM text, RTF, CSV and string formats are rendered in the system code page, Unicode text as UTF-16, HTML and XAML as UTF-8, all null terminated. A file drop list is rendered as a wide `DROPFILES` block. `byte[]` and `MemoryStream` values are copied unchanged under any format.
- `SetData` reads the same text and file drop blocks back into the data object and, when `release` is true, frees the block and clears the medium.
- Unsupported requests fail with the OLE HRESULTs: `DV_E_FORMATETC` for a missing or unrenderable format, `DV_E_TYMED` for a medium other than global memory, `DV_E_DVASPECT` for an aspect other than content, `OLE_E_ADVISENOTSUPPORTED` for `DAdvise`, `DUnadvise` and `EnumDAdvise`, and `E_NOTIMPL` for `GetDataHere` and for `EnumFormatEtc` in the set direction. `GetCanonicalFormatEtc` returns `DATA_S_SAMEFORMATETC`. `QueryGetData` returns `S_FALSE` for format identifier zero.
- Failures are raised with `Marshal.GetExceptionForHR`, so `HResult` carries the code (`COMException` for the `DV_E_*` and `OLE_E_*` codes, `NotImplementedException` for `E_NOTIMPL`).

## What does not

- `SetData` cannot store binary formats, because a global memory block carries no size on Linux and macOS and the size is not queried on Windows either. It fails with `DV_E_FORMATETC`.
- Bitmap, metafile and other GDI media (`TYMED_GDI`, `TYMED_ENHMF`) are not rendered; the bitmap format is offered only as encoded bytes through global memory.
- Managed objects stored under custom formats (serialized objects) are not rendered.
- On Windows the blocks are `LocalAlloc` memory from `Marshal.AllocHGlobal`, not `GlobalAlloc` memory, so native code must not release them with `ReleaseStgMedium`.

Verified on Linux. Not verified on Windows or macOS.
