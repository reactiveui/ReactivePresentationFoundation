# Image decoder host snapshots

`RPF.Presentation.BitmapSourceHost.CreateEncodedSnapshot` is an RPF host extension. It combines the original encoded image bytes with an initialized `BitmapSource` containing the image's native decoded pixels and palette. The returned snapshot owns independent copies of both, so later changes to the input bytes or source do not change it. Decoder hosts must supply pixels and metadata that describe the encoded image.

This API is specific to RPF and is not part of WPF. It lets a decoder retain native indexed samples and palettes while preserving the original image data for later encoding or serialization.

Decoders may also implement `System.Windows.Media.IImageDecoderWithOptions` to receive `BitmapImage` creation options. Existing `IImageDecoder` implementations remain supported and receive the original optionless decode call.

A `BitmapImage` whose container is PNG, JPEG or BMP reads the header of the encoded bytes itself (size, native pixel format, palette, resolution), so a host may keep returning `Bgra32` pixels for gray, indexed, 16-bit and CMYK files: the image converts them to the closest rendering format. The host is called at the first pixel read for `OnDemand`, `Default` and `None`, and once per request for `None`.

Verified on Linux. Not verified on Windows or macOS.
