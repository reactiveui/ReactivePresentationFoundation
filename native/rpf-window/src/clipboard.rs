//! OS clipboard transport. Wire records: u32 count, repeated u32 name length,
//! u32 payload length, UTF-8 name bytes, payload bytes (little endian).
#[cfg(not(target_os = "windows"))]
use clipboard_rs::{ClipboardContent, RustImageData};
use clipboard_rs::common::RustImage;
use clipboard_rs::{Clipboard, ClipboardContext, ContentFormat};
use std::sync::{Mutex, OnceLock};

static CONTEXT: OnceLock<Mutex<ClipboardContext>> = OnceLock::new();

#[cfg(any(target_os = "windows", test))]
mod windows_transaction;
#[cfg(any(target_os = "windows", test))]
mod windows_api;
#[cfg(any(target_os = "windows", test))]
mod windows_packet;
#[cfg(target_os = "windows")]
mod windows_sys;

#[cfg(target_os = "windows")]
thread_local! {
    // The window is destroyed on its creating thread, after all its transactions.
    static WINDOWS_CLIPBOARD_OWNER: std::cell::RefCell<Option<windows_api::Owner>> = const { std::cell::RefCell::new(None) };
}

fn rich_text(context: &ClipboardContext) -> clipboard_rs::common::Result<Vec<u8>> {
    #[cfg(target_os = "macos")]
    {
        // RTF is an encoded document, not an NSString representation. Read the
        // public RTF pasteboard data that was published by ClipboardContent::Rtf.
        context.get_buffer("public.rtf")
    }
    #[cfg(not(target_os = "macos"))]
    {
        context.get_rich_text().map(String::into_bytes)
    }
}

fn html(context: &ClipboardContext) -> clipboard_rs::common::Result<String> {
    #[cfg(target_os = "windows")]
    {
        // The provider reads StartHTML/EndHTML, including its added wrapper.
        // WPF HTML represents the fragment; validate and use byte offsets.
        let bytes = context.get_buffer("HTML Format")?;
        let value = std::str::from_utf8(&bytes)?;
        let offset = |key: &str| -> clipboard_rs::common::Result<usize> {
            let line = value
                .lines()
                .find_map(|line| line.strip_prefix(key))
                .ok_or("CF_HTML is missing a fragment offset")?;
            Ok(line.trim().parse()?)
        };
        let start = offset("StartFragment:")?;
        let end = offset("EndFragment:")?;
        let fragment = bytes
            .get(start..end)
            .ok_or("CF_HTML fragment offsets are invalid")?;
        Ok(std::str::from_utf8(fragment)?.to_owned())
    }
    #[cfg(not(target_os = "windows"))]
    {
        context.get_html()
    }
}
fn context() -> Result<&'static Mutex<ClipboardContext>, ()> {
    if let Some(value) = CONTEXT.get() {
        return Ok(value);
    }
    let value = ClipboardContext::new().map_err(|_| ())?;
    let _ = CONTEXT.set(Mutex::new(value));
    CONTEXT.get().ok_or(())
}
fn u32_at(bytes: &[u8], offset: &mut usize) -> Result<usize, ()> {
    let end = offset.checked_add(4).ok_or(())?;
    let value = u32::from_le_bytes(
        bytes
            .get(*offset..end)
            .ok_or(())?
            .try_into()
            .map_err(|_| ())?,
    );
    *offset = end;
    Ok(value as usize)
}
pub(crate) fn records(bytes: &[u8]) -> Result<Vec<(String, Vec<u8>)>, ()> {
    let mut offset = 0;
    let count = u32_at(bytes, &mut offset)?;
    if count > 1024 {
        return Err(());
    }
    let mut result = Vec::with_capacity(count);
    for _ in 0..count {
        let names = u32_at(bytes, &mut offset)?;
        let size = u32_at(bytes, &mut offset)?;
        let end = offset.checked_add(names).ok_or(())?;
        let name = std::str::from_utf8(bytes.get(offset..end).ok_or(())?)
            .map_err(|_| ())?
            .to_owned();
        offset = end;
        let end = offset.checked_add(size).ok_or(())?;
        let data = bytes.get(offset..end).ok_or(())?.to_vec();
        offset = end;
        result.push((name, data));
    }
    if offset != bytes.len() {
        return Err(());
    }
    Ok(result)
}
pub(crate) fn encode(records: Vec<(String, Vec<u8>)>) -> Vec<u8> {
    let mut result = Vec::new();
    result.extend_from_slice(&(records.len() as u32).to_le_bytes());
    for (name, data) in records {
        result.extend_from_slice(&(name.len() as u32).to_le_bytes());
        result.extend_from_slice(&(data.len() as u32).to_le_bytes());
        result.extend_from_slice(name.as_bytes());
        result.extend_from_slice(&data);
    }
    result
}

#[cfg(target_os = "windows")]
fn set_windows(records: &[(String, Vec<u8>)]) -> Result<(), i32> {
    WINDOWS_CLIPBOARD_OWNER.with(|owner| windows_packet::publish(windows_sys::API, owner, records))
}
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_clipboard_set(data: *const u8, length: u32, copy: u32) -> i32 {
    if data.is_null() || length > 128 * 1024 * 1024 {
        return -1;
    }
    // X11 selection ownership cannot guarantee persistence without a clipboard manager.
    #[cfg(target_os = "linux")]
    if copy != 0 {
        return -3;
    }
    #[cfg(not(target_os = "linux"))]
    let _ = copy;
    let Ok(records) = records(unsafe { std::slice::from_raw_parts(data, length as usize) }) else {
        return -1;
    };
    #[cfg(target_os = "linux")]
    if pure_wayland() {
        return match crate::unix_window::set_wayland_clipboard(records) {
            Ok(()) => 0,
            Err(error) => {
                eprintln!("Core Wayland clipboard publication failed: {error}");
                -2
            }
        };
    }
    #[cfg(target_os = "windows")]
    {
        match set_windows(&records) {
            Ok(()) => 0,
            Err(code) => code,
        }
    }
    #[cfg(not(target_os = "windows"))]
    {
        let Ok(context) = context() else {
            return -2;
        };
        let Ok(context) = context.lock() else {
            return -2;
        };
        let mut contents = Vec::new();
        // Windows image publication clears existing data; publish it before other formats.
        for (name, bytes) in &records {
            if name == "Bitmap" {
                let Ok(image) = RustImageData::from_bytes(bytes) else {
                    return -1;
                };
                contents.push(ClipboardContent::Image(image));
            }
        }
        for (name, bytes) in &records {
            let value = match name.as_str() {
                "Text" | "UnicodeText" => match String::from_utf8(bytes.clone()) {
                    Ok(text) => ClipboardContent::Text(text),
                    Err(_) => return -1,
                },
                "Rich Text Format" => match String::from_utf8(bytes.clone()) {
                    Ok(text) => ClipboardContent::Rtf(text),
                    Err(_) => return -1,
                },
                "HTML Format" => match String::from_utf8(bytes.clone()) {
                    Ok(text) => ClipboardContent::Html(text),
                    Err(_) => return -1,
                },
                "Bitmap" => ClipboardContent::Other(
                    "application/x-rpf-bitmap-encoded".to_owned(),
                    bytes.clone(),
                ),
                _ => ClipboardContent::Other(name.clone(), bytes.clone()),
            };
            contents.push(value);
        }
        if let Err(error) = context.set(contents) {
            eprintln!("Clipboard publication failed: {error}");
            return -2;
        }
        // Upstream Windows set ignores individual format failures. Confirm publication.
        for (name, bytes) in records {
            let value = match name.as_str() {
                "Text" | "UnicodeText" => context.get_text().map(String::into_bytes),
                "Rich Text Format" => rich_text(&context),
                "HTML Format" => html(&context).map(String::into_bytes),
                "Bitmap" => context.get_buffer("application/x-rpf-bitmap-encoded"),
                _ => context.get_buffer(&name),
            };
            match value {
                Ok(value) if value == bytes => {}
                Ok(value) => {
                    eprintln!(
                        "Clipboard format {name} length mismatch: {} expected, {} received",
                        bytes.len(),
                        value.len()
                    );
                    return -2;
                }
                Err(error) => {
                    eprintln!("Clipboard format {name} retrieval failed: {error}");
                    return -2;
                }
            }
        }
        0
    }
}
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_clipboard_get(data: *mut *mut u8, length: *mut u32) -> i32 {
    if data.is_null() || length.is_null() {
        return -1;
    }
    unsafe {
        *data = std::ptr::null_mut();
        *length = 0;
    }
    #[cfg(target_os = "linux")]
    if pure_wayland() {
        return match crate::unix_window::get_wayland_clipboard() {
            Ok(values) => return_bytes(encode(values), data, length),
            Err(error) => {
                eprintln!("Core Wayland clipboard retrieval failed: {error}");
                -2
            }
        };
    }
    let Ok(context) = context() else {
        return -2;
    };
    let Ok(context) = context.lock() else {
        return -2;
    };
    let Ok(formats) = context.available_formats() else {
        return -2;
    };
    let mut values = Vec::new();
    if context.has(ContentFormat::Text)
        && let Ok(text) = context.get_text()
    {
        values.push(("UnicodeText".to_owned(), text.into_bytes()));
    }
    if context.has(ContentFormat::Rtf)
        && let Ok(bytes) = rich_text(&context)
    {
        values.push(("Rich Text Format".to_owned(), bytes));
    }
    if context.has(ContentFormat::Html)
        && let Ok(text) = html(&context)
    {
        values.push(("HTML Format".to_owned(), text.into_bytes()));
    }
    if let Ok(encoded) = context.get_buffer("application/x-rpf-bitmap-encoded") {
        values.push(("Bitmap".to_owned(), encoded));
    } else if context.has(ContentFormat::Image)
        && let Ok(image) = context.get_image()
        && let Ok(png) = image.to_png()
    {
        values.push(("Bitmap".to_owned(), png.get_bytes().to_vec()));
    }
    for name in formats {
        if ![
            "UnicodeText",
            "Text",
            "Rich Text Format",
            "HTML Format",
            "Bitmap",
        ]
        .contains(&name.as_str())
            && let Ok(value) = context.get_buffer(&name)
        {
            values.push((name, value));
        }
    }
    return_bytes(encode(values), data, length)
}

fn return_bytes(bytes: Vec<u8>, data: *mut *mut u8, length: *mut u32) -> i32 {
    let bytes = bytes.into_boxed_slice();
    if bytes.len() > u32::MAX as usize {
        return -2;
    }
    unsafe {
        *length = bytes.len() as u32;
        *data = Box::into_raw(bytes) as *mut u8;
    }
    0
}

/// Returns the current clipboard image as a little-endian width and height followed
/// by tightly packed RGBA8 pixels. The returned buffer must be released with
/// `rpf_clipboard_free` using the exact length.
///
/// # Safety
/// `data` and `length` must point to writable storage for one pointer and one u32.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_clipboard_get_image(data: *mut *mut u8, length: *mut u32) -> i32 {
    if data.is_null() || length.is_null() {
        return -1;
    }
    unsafe {
        *data = std::ptr::null_mut();
        *length = 0;
    }
    #[cfg(target_os = "linux")]
    if pure_wayland() {
        let Ok(values) = crate::unix_window::get_wayland_clipboard() else {
            return -2;
        };
        let Some((_, encoded)) = values.into_iter().find(|(name, _)| name == "Bitmap") else {
            return -2;
        };
        let Ok(image) = RustImageData::from_bytes(&encoded) else {
            return -2;
        };
        let Ok(rgba) = image.to_rgba8() else {
            return -2;
        };
        return return_rgba_image(rgba, data, length);
    }
    let Ok(context) = context() else {
        return -2;
    };
    let Ok(context) = context.lock() else {
        return -2;
    };
    let Ok(image) = context.get_image() else {
        return -2;
    };
    let Ok(rgba) = image.to_rgba8() else {
        return -2;
    };
    return_rgba_image(rgba, data, length)
}

fn return_rgba_image(
    rgba: image::RgbaImage,
    data: *mut *mut u8,
    length: *mut u32,
) -> i32 {
    let (width, height) = rgba.dimensions();
    let Some(pixel_count) = (width as usize).checked_mul(height as usize) else {
        return -2;
    };
    let Some(pixel_bytes) = pixel_count.checked_mul(4) else {
        return -2;
    };
    // Cap both the dimensions and allocation size before copying clipboard pixels.
    if width == 0 || height == 0 || width > 8192 || height > 8192 || pixel_bytes > 64 * 1024 * 1024
    {
        return -2;
    }
    let pixels = rgba.into_raw();
    if pixels.len() != pixel_bytes {
        return -2;
    }
    let mut packet = Vec::with_capacity(8 + pixel_bytes);
    packet.extend_from_slice(&width.to_le_bytes());
    packet.extend_from_slice(&height.to_le_bytes());
    packet.extend_from_slice(&pixels);
    let packet = packet.into_boxed_slice();
    unsafe {
        *length = packet.len() as u32;
        *data = Box::into_raw(packet) as *mut u8;
    }
    0
}
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_clipboard_free(data: *mut u8, length: u32) {
    if !data.is_null() {
        drop(unsafe { Box::from_raw(std::ptr::slice_from_raw_parts_mut(data, length as usize)) });
    }
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_clipboard_clear() -> i32 {
    #[cfg(target_os = "linux")]
    if pure_wayland() {
        return match crate::unix_window::clear_wayland_clipboard() {
            Ok(()) => 0,
            Err(error) => {
                eprintln!("Core Wayland clipboard clear failed: {error}");
                -2
            }
        };
    }
    let Ok(context) = context() else {
        return -2;
    };
    let Ok(context) = context.lock() else {
        return -2;
    };
    if context.clear().is_ok() { 0 } else { -2 }
}

#[cfg(target_os = "linux")]
fn pure_wayland() -> bool {
    std::env::var_os("DISPLAY").is_none_or(|value| value.is_empty())
        && std::env::var_os("WAYLAND_DISPLAY").is_some_and(|value| !value.is_empty())
}

#[cfg(test)]
mod tests {
    use super::{encode, records};

    #[test]
    fn packet_preserves_formatted_unicode_and_binary_representations() {
        let values = vec![
            ("UnicodeText".to_owned(), "café λ 🙂\r\nsecond paragraph".as_bytes().to_vec()),
            ("Rich Text Format".to_owned(), br"{\rtf1\ansi\uc1{\fonttbl{\f0 Arial;}}\b bold\b0\par\u955?\u-10179?\u-8638?}".to_vec()),
            ("Xaml".to_owned(), "<Paragraph>café λ 🙂</Paragraph>".as_bytes().to_vec()),
            ("XamlPackage".to_owned(), vec![0x50, 0x4b, 0, 0xff, 0x80, 0, 1]),
        ];
        let packet = encode(values.clone());
        assert_eq!(records(&packet), Ok(values));
    }

    #[test]
    fn packet_rejects_every_truncated_record_and_trailing_data() {
        let packet = encode(vec![("Rich Text Format".to_owned(), br"{\rtf1\ansi test}".to_vec())]);
        for length in 0..packet.len() {
            assert!(records(&packet[..length]).is_err(), "accepted truncated packet length {length}");
        }
        let mut trailing = packet;
        trailing.push(0);
        assert!(records(&trailing).is_err());
    }

    #[test]
    fn packet_rejects_invalid_utf8_format_names_and_unbounded_lengths() {
        let mut packet = 1_u32.to_le_bytes().to_vec();
        packet.extend_from_slice(&1_u32.to_le_bytes());
        packet.extend_from_slice(&0_u32.to_le_bytes());
        packet.push(0xff);
        assert!(records(&packet).is_err());

        let mut packet = 1_u32.to_le_bytes().to_vec();
        packet.extend_from_slice(&1_u32.to_le_bytes());
        packet.extend_from_slice(&u32::MAX.to_le_bytes());
        packet.push(b'a');
        assert!(records(&packet).is_err());
        assert!(records(&1025_u32.to_le_bytes()).is_err());
    }
}
