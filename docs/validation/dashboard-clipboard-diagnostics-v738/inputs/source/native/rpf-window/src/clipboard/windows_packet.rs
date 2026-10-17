//! Prepare wire representations before the transaction, using the real image codecs.
use super::windows_api::{self, Owner, WinApi};
use super::windows_transaction::{Format, Representation};
use clipboard_rs::{common::RustImage, RustImageData};
use std::cell::RefCell;

fn prepare(records: &[(String, Vec<u8>)]) -> Result<Vec<Representation>, i32> {
    let mut prepared = Vec::new();
    for (name, bytes) in records {
        match name.as_str() {
            "Text" | "UnicodeText" => {
                let text = std::str::from_utf8(bytes).map_err(|_| -1)?;
                let unicode = text.encode_utf16().chain(std::iter::once(0))
                    .flat_map(u16::to_le_bytes).collect();
                // CF_UNICODETEXT and CF_DIB are fixed Win32 format identifiers.
                prepared.push(Representation { format: Format::Standard(13), bytes: unicode, html: false });
            }
            "Bitmap" => {
                let image = RustImageData::from_bytes(bytes).map_err(|_| -1)?;
                let png = image.to_png().map_err(|_| -1)?;
                // This is the exact implementation of RustImage::to_bitmap,
                // exposed cross-platform so the real codec can be tested here.
                let bitmap = image.encode_image(image::ColorType::Rgba8, image::ImageFormat::Bmp)
                    .map_err(|_| -1)?;
                // CF_DIB excludes the 14-byte BITMAPFILEHEADER.
                let dib = bitmap.get_bytes().get(14..).ok_or(-1)?;
                prepared.push(Representation { format: Format::Registered("PNG".to_owned()), bytes: png.get_bytes().to_vec(), html: false });
                prepared.push(Representation { format: Format::Standard(8), bytes: dib.to_vec(), html: false });
                prepared.push(Representation { format: Format::Registered("application/x-rpf-bitmap-encoded".to_owned()), bytes: bytes.clone(), html: false });
            }
            _ => {
                let is_html = name == "HTML Format";
                if is_html || name == "Rich Text Format" {
                    std::str::from_utf8(bytes).map_err(|_| -1)?;
                }
                prepared.push(Representation { format: Format::Registered(name.clone()), bytes: bytes.clone(), html: is_html });
            }
        }
    }
    Ok(prepared)
}

pub(super) fn publish(api: WinApi, owner: &RefCell<Option<Owner>>, records: &[(String, Vec<u8>)]) -> Result<(), i32> {
    // Complete decoding before registration, owner creation or clipboard replacement.
    let prepared = prepare(records)?;
    windows_api::publish(api, owner, &prepared).map_err(|failure| {
        eprintln!("Windows clipboard publication failed: stage={:?}, win32={}, format={:?}, close_win32={:?}",
            failure.stage, failure.os_error, failure.format, failure.close_error);
        failure.stage as i32
    })
}

#[cfg(test)]
mod tests {
    use super::*;

    fn standard(record: &Representation, format: u32, bytes: &[u8]) {
        assert!(matches!(record.format, Format::Standard(value) if value == format));
        assert_eq!(record.bytes, bytes);
        assert!(!record.html);
    }

    fn registered(record: &Representation, name: &str, bytes: &[u8], html: bool) {
        assert!(matches!(&record.format, Format::Registered(value) if value == name));
        assert_eq!(record.bytes, bytes);
        assert_eq!(record.html, html);
    }

    #[test]
    fn utf8_text_encodes_exact_little_endian_utf16_with_empty_and_surrogate_pair_terminators() {
        let records = prepare(&[
            ("Text".to_owned(), Vec::new()),
            ("UnicodeText".to_owned(), "café λ 🙂\r\n".as_bytes().to_vec()),
        ]).unwrap();
        standard(&records[0], 13, &[0, 0]);
        standard(&records[1], 13, &[99, 0, 97, 0, 102, 0, 233, 0, 32, 0, 187, 3, 32, 0,
            61, 216, 66, 222, 13, 0, 10, 0, 0, 0]);
        assert!(prepare(&[]).unwrap().is_empty());
    }

    #[test]
    fn html_rtf_and_opaque_bytes_preserve_names_payload_and_html_flag() {
        let input = [
            ("HTML Format".to_owned(), "<b>日本語 λ 🙂</b>".as_bytes().to_vec()),
            ("Rich Text Format".to_owned(), br"{\rtf1\ansi text}".to_vec()),
            ("XamlPackage".to_owned(), vec![0, 255, 128, 0]),
            ("日本語 λ".to_owned(), Vec::new()),
        ];
        let records = prepare(&input).unwrap();
        for (index, (name, bytes)) in input.iter().enumerate() {
            registered(&records[index], name, bytes, index == 0);
        }
        for name in ["HTML Format", "Rich Text Format"] {
            let records = prepare(&[(name.to_owned(), Vec::new())]).unwrap();
            registered(&records[0], name, &[], name == "HTML Format");
        }
    }

    #[test]
    fn malformed_text_rtf_html_and_images_are_rejected_before_publication() {
        for name in ["Text", "UnicodeText", "HTML Format", "Rich Text Format", "Bitmap"] {
            assert!(matches!(prepare(&[(name.to_owned(), vec![255])]), Err(-1)), "{name}");
        }
    }

    #[test]
    fn real_codec_preserves_strided_bitmap_rows_in_png_dib_and_original_alias() {
        // One 24-bit pixel per row needs a padding byte; BMP stores bottom row first.
        let mut bitmap = b"BM".to_vec();
        bitmap.extend_from_slice(&62_u32.to_le_bytes());
        bitmap.extend_from_slice(&[0; 4]);
        bitmap.extend_from_slice(&54_u32.to_le_bytes());
        for value in [40_u32, 1, 2] { bitmap.extend_from_slice(&value.to_le_bytes()); }
        bitmap.extend_from_slice(&1_u16.to_le_bytes());
        bitmap.extend_from_slice(&24_u16.to_le_bytes());
        for value in [0_u32, 8, 0, 0, 0, 0] { bitmap.extend_from_slice(&value.to_le_bytes()); }
        bitmap.extend_from_slice(&[0, 0, 255, 0, 0, 255, 0, 0]);
        let records = prepare(&[("Bitmap".to_owned(), bitmap.clone())]).unwrap();
        assert_eq!(records.len(), 3);
        assert!(matches!(&records[0].format, Format::Registered(name) if name == "PNG"));
        let png = RustImageData::from_bytes(&records[0].bytes).unwrap().to_rgba8().unwrap();
        assert_eq!(png.dimensions(), (1, 2));
        assert_eq!(png.into_raw(), [0, 255, 0, 255, 255, 0, 0, 255]);
        let dib = &records[1].bytes;
        assert!(matches!(records[1].format, Format::Standard(8)));
        assert_eq!(u32::from_le_bytes(dib[4..8].try_into().unwrap()), 1);
        assert_eq!(u32::from_le_bytes(dib[8..12].try_into().unwrap()), 2);
        assert_eq!(u16::from_le_bytes(dib[14..16].try_into().unwrap()), 32);
        // The codec emits a 108-byte BITMAPV4HEADER and bottom-up BGRA pixels.
        assert_eq!(u32::from_le_bytes(dib[..4].try_into().unwrap()), 108);
        assert_eq!(&dib[108..], &[0, 0, 255, 255, 0, 255, 0, 255]);
        assert!(!records[0].html && !records[1].html);
        registered(&records[2], "application/x-rpf-bitmap-encoded", &bitmap, false);
    }
}
