# Native images, icons, sections, Direct3D surfaces and cursor handles

`System.Windows.Interop.Imaging`, `InteropBitmap`, `D3DImage` and `CursorInteropHelper` turn native objects into WPF types. The native calls sit behind an internal interface (`RPF.Presentation.Native.IInteropNative`, `ID3DBackBufferFactory`) so that tests run the logic with in-memory fakes on every platform.

## Imaging

- `CreateBitmapSourceFromHBitmap(bitmap, palette, sourceRect, sizeOptions)` reads the HBITMAP with `GetObjectW` and `GetDIBits` as 32 bits per pixel BGRA, honouring the palette (`SelectPalette`, `RealizePalette`). A bitmap with 32 bits keeps its alpha and gives `Pbgra32`; any other depth is read as opaque and gives `Bgr32`. `sourceRect` cuts the bitmap first (an empty rectangle is the whole bitmap, a rectangle outside throws `ArgumentException`); then `BitmapSizeOptions` apply (width and height by area averaging that respects alpha, or a clockwise quarter turn).
- `CreateBitmapSourceFromHIcon(icon, sourceRect, sizeOptions)` reads `GetIconInfo`. When the colour bitmap carries alpha it is used as is; otherwise the alpha comes from the AND mask (a set mask bit is transparent). An icon with only a monochrome bitmap is drawn from the double-height mask. Both bitmaps are deleted after reading.
- `CreateBitmapSourceFromMemorySection(section, pixelWidth, pixelHeight, format, stride, offset)` returns an `InteropBitmap` over the mapped view. A zero handle throws `ArgumentNullException`; sizes, stride and offset are validated.
- Zero handles throw `ArgumentNullException`; a handle that is not a bitmap or icon throws `ArgumentException`.

### InteropBitmap

A bitmap made from a memory section is a live view of the section (WPF keeps a WIC bitmap over the section). `CopyPixels` reads the section as it is now, at the offset and stride of the creation call, without calling `Invalidate`; a partial rectangle that starts inside a byte (an `Indexed1`, `Indexed2` or `Indexed4` pixel) is repacked from the live rows. What is drawn is the snapshot that `Invalidate()` and `Invalidate(Int32Rect?)` copy again before they raise `Changed`: for the formats that the WPF render thread reads straight from the bitmap (`Indexed1`, `BlackWhite`, `Indexed2`, `Gray2`, `Indexed4`, `Gray4`, `Indexed8`, `Gray8`, `Bgr555`, `Bgr565`, `Bgr32`, `Bgra32`, `Pbgra32`) only the rows and columns of the dirty rectangle are copied; for every other format the whole bitmap is copied again. A rectangle outside the bitmap throws `ArgumentOutOfRangeException`; a rectangle without area does nothing. `Clone()` and `CloneCurrentValue()` take a fixed copy of the pixels of the moment of the clone (the view is not shared, as the clones of WPF cache the pixels); a clone is not live and raises `Changed` only for its own changes. The behaviour of the live section is taken from the WPF reference implementation and has not been compared with WPF on Windows.

### Section handle on Linux and macOS (RPF addition)

WPF's section handle is a Windows file mapping. On Windows RPF uses `MapViewOfFile`. On Linux and macOS the handle is a POSIX file descriptor of a regular file or shared memory object; RPF maps it read-only and shared with `mmap` (checking the file size with `lseek` first, so a short file is rejected instead of faulting). The descriptor stays owned by the caller. `HBITMAP` and `HICON` have no meaning outside Windows and throw `PlatformNotSupportedException`.

## D3DImage

On Windows `SetBackBuffer(IDirect3DSurface9, pointer[, enableSoftwareFallback])` accepts an `IDirect3DSurface9`. RPF calls the COM interface through function pointers on the vtable (no reflection, Native AOT compatible), keeps a reference with `AddRef`, and releases it when another buffer or `IntPtr.Zero` is set or the image is collected. Supported formats are A8R8G8B8 (premultiplied alpha), X8R8G8B8 and A2R10G10B10 (reduced to eight bits). On `Unlock` the union of the dirty rectangles is copied through a system-memory staging surface (`GetRenderTargetData`, or a direct lock when the surface is lockable), then `Changed` is raised. A lost device (`TestCooperativeLevel`) sets `IsFrontBufferAvailable` to false and raises `IsFrontBufferAvailableChanged`; the surface is released unless `enableSoftwareFallback` is true, in which case the last pixels stay visible. The image is shown from a CPU copy of the surface, not shared with the GPU (RPF addition: WPF composes the Direct3D surface directly).

On Linux and macOS there is no Direct3D 9: `SetBackBuffer` with a non-zero pointer throws `PlatformNotSupportedException`; lock state, argument checks and `IntPtr.Zero` behave as in WPF.

## CursorInteropHelper

`Create(SafeHandle)` returns a `Cursor` for a native cursor handle and keeps the handle until the cursor is disposed or collected. A null handle throws `ArgumentNullException`; an invalid handle gives a cursor that hides the pointer.

- Windows: an `HCURSOR`, read with `GetIconInfo` as an icon with a hot spot. The handle object itself is passed to the native call (SafeHandle marshalling), so it stays referenced while it is read.
- macOS: a pointer to an `NSCursor`, kept alive with `objc_retain` while it is read. The AppKit backend registers `RPF.Presentation.NativeCursorHandles.Reader` (an `INativeCursorHandleReader`, an RPF addition) at start; it draws the cursor image into straight BGRA.
- Linux (Wayland): a cursor handle has no native meaning, so `PlatformNotSupportedException` is thrown.

The image is encoded as a 32 bits per pixel `.cur` and shown by the custom cursor path of each platform (docs/cursor.md).

The GDI, Direct3D 9 and AppKit code compiles only on its platform and has not been run, the equivalence with WIC and WPF for hot spots and premultiplied alpha is unchecked, and the live section is tested with fake backends and a real `mmap` of a temporary file only.

Verified on Linux. Not verified on Windows or macOS.
