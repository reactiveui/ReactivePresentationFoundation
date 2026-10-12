# Portable clipboard transport

The managed PresentationFramework clipboard API uses an injected `IClipboardBackend`.
`RustWpfBootstrap.Initialize()` installs `RustClipboardBackend`; PresentationFramework
does not reference the Rust host. A missing backend throws instead of silently storing
process-local clipboard data.

The native bridge uses [clipboard-rs 0.3.5](https://github.com/ChurchTao/clipboard-rs)
with image and Wayland features. It publishes one multi-format OS clipboard operation.
Text and UnicodeText map to native Unicode text. RTF and HTML use native rich-text
representations, including Windows CF_HTML conversion. Xaml, XamlPackage, and custom
format names use native byte-buffer formats. Encoded bitmap bytes are preserved in
`application/x-rpf-bitmap-encoded`; a decoded image is additionally published in the
platform image representation (PNG and Windows DIB). External native images are read
and returned as PNG when no preserved representation exists.

Text, UnicodeText, RTF, HTML and XAML cross the ABI as UTF-8. Windows Unicode clipboard
encoding is handled by the native provider. XamlPackage and bitmap payloads are byte
arrays. The bridge publishes images before other formats because the Windows provider
clears existing data when publishing an image. It verifies all requested representations
by reading them back, because the provider can otherwise ignore individual write errors.
This verification reports failures but does not make native publication transactional.

## Binary ABI

`rpf_clipboard_set(bytes, length, copy)` consumes borrowed bytes synchronously.
`rpf_clipboard_get(out pointer, out length)` allocates an owned snapshot.
`rpf_clipboard_free(pointer, length)` must release that exact pointer and length once.
`rpf_clipboard_clear()` clears the OS clipboard. No managed pointer is retained.

`rpf_clipboard_get_image(out pointer, out length)` independently reads the current
native image and allocates a packet containing little-endian uint32 width, uint32
height, then tightly packed RGBA8 pixels in row-major order. It does not return the
preserved encoded `Bitmap` alias from `rpf_clipboard_get`. Call
`rpf_clipboard_free(pointer, length)` once with the returned values. Images are limited
to dimensions no larger than 8192 by 8192 and 64 MiB of pixel bytes; status 0 means
success, -1 invalid output pointers, and -2 clipboard/image retrieval or bounds failure.

The packet is little endian: uint32 record count, followed for each record by uint32
UTF-8 name length, uint32 payload length, name bytes, and payload bytes. Set packets
are limited to 128 MiB and 1024 records. Truncated packets and trailing bytes fail
before accessing the clipboard. Status 0 means success, -1 invalid input, -2 OS
clipboard failure, and -3 unsupported persistence.

## Platform restrictions and verification

Windows and macOS publish immediate OS-owned data. Linux selects Wayland at runtime
when available, otherwise X11. X11 retains a selection-owner thread through a native
context with process lifetime. Clipboard availability requires a working display/server.
Linux `copy=true` currently throws `PlatformNotSupportedException`: this bridge cannot
guarantee persistence after process exit through a clipboard manager. This remains a
compatibility gap, not an implementation of persistent WPF clipboard copies.

Local win-x64 GNU release compilation passed. All six native target builds and native
cross-process format/persistence tests on Windows, Linux, and macOS remain required
before claiming complete portable compatibility. Managed tests use TUnit assertions;
`ClipboardDataTests` cover independent formats, conversion opt-out, and byte ownership.
`ClipboardAbiTests` call the real native DLL to verify malformed packets. OS clipboard
operation tests must be serialized because the clipboard is shared system state.
