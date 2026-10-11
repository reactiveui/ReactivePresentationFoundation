# RenderTargetBitmap construction

The `RenderTargetBitmap` constructor checks its arguments in the order of WPF:

1. `PixelFormats.Default` means `PixelFormats.Pbgra32`. Any other format other than `Pbgra32` throws an `ArgumentException` for `pixelFormat`
   with the WPF message "'{format}' PixelFormat is not supported for this operation."
2. A `pixelWidth` or `pixelHeight` that is not positive throws an `ArgumentOutOfRangeException` for that parameter.
3. A resolution below the WPF `DBL_EPSILON` (2.22e-16), which includes zero and negative values, becomes 96.

`Clear` makes every pixel transparent and `Render` draws a visual over the current contents, as before. `Render` needs a visual rasterizer from the
rendering host.

Verified on Linux. Not verified on Windows or macOS.
