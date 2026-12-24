# JPEG fixtures

Two tiny JPEG files for the thumbnail tests, made by the WPF `JpegBitmapEncoder` at 96 DPI.

- `exif-primary.jpg` is a 3 by 2 red image.
- `exif-thumb.jpg` is a 1 by 1 green image.

The tests place the thumbnail inside the EXIF data of the primary image.
**EXIF** is the block of camera data inside a JPEG file.

## Run it

Run the parent project's tests. See [BitmapSourcePixelOracle](../README.md).

A failure means the thumbnail is not found or does not decode to the expected color.
