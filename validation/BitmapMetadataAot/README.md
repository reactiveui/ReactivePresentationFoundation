# BitmapMetadataAot

Runs the bitmap metadata tests from `tests/RPF.Media.Tests` under Native AOT.
They read EXIF, XMP, IPTC, text and GIF metadata through the public API.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/BitmapMetadataAot/BitmapMetadataAot.csproj -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -o artifacts/BitmapMetadataAot
artifacts/BitmapMetadataAot/RPF.Media.Tests --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
