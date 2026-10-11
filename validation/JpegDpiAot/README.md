# JPEG resolution Native AOT fixture

This fixture links the production JPEG and EXIF resolution readers with the
shared TUnit contract cases. It verifies the metadata readers under Native AOT;
it does not publish the Skia decoder or the complete presentation framework.

On Linux x64:

```sh
dotnet publish validation/JpegDpiAot -c Release -r linux-x64
validation/JpegDpiAot/bin/Release/net10.0/linux-x64/publish/JpegDpiAot
```

The same contract cases run against WPF 10.0.13 in `validation/BitmapDpiOracle`
and the Skia decoder in `tests/RPF.Wpf.Skia.Tests`.
