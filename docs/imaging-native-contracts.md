# WPF 11 bitmap conversion checks

The reference is Windows Desktop 11.0.0 with UseWPF and no RPF references. The public entry points are BitmapSource.Create, FormatConvertedBitmap and CopyPixels.

* `ImagingNativeContractTests` compares a 4 × 2 mixed-alpha BGRA32 image converted to Bgr24, Bgr32, Pbgra32, Gray8, Gray16, Bgr565 and Bgr555. A separate case checks source-created BitmapFrame defaults.
* `ImagingPackedNativeTests` checks packed color output over a 256-pixel corpus. WIC discards low bits instead of scaling to the nearest representable component.
* `Gray16NativeTransferTests` checks every RGB triple. For each red plane, green indexes rows and blue indexes columns. Alpha is blue XOR red. The test hashes the concatenated little-endian Gray16 output and compares it with WPF.

## Gray16 calibration

The input is the single-precision sum of the existing weighted red and green table values, followed by blue. The WPF output is monotone over these luminances. WIC omits positive multiples of 256 in the expanded 16-bit output. Removing those gaps yields 65,280 transitions in 255 intervals of 256 steps each.

To reproduce the coefficients, sort the RGB cube by luminance. For each transition k within an interval (zero-based), bound its threshold by the greatest luminance below the transition (exclusive) and the least luminance reaching it (inclusive). Fit a line `first + k * spacing` within all 256 bounds. Intersect the pairwise bounds on spacing, take the midpoint, then take the midpoint of the resulting bounds on first. Store first and the reciprocal spacing as doubles. The converter finds the last interval whose first threshold was reached, counts the crossed steps and restores the skipped codes.

These observations apply to BGRA32 sources. The frame defaults do not establish codec-specific thumbnail, metadata or deferred decoding behavior.

## Windows color management

With the Windows system sRGB profile (SHA-256 `2B3AA1645779A9E634744FAF9B01E9102B0C9B88FD6DECED7934DF86B949AF7E`), WPF produces `19 1A 19 80` in hexadecimal for straight BGRA `33 33 33 80` converted to Pbgra32. Passing Pbgra32 directly to the WIC transform preserves precision through alpha association. The WPF reference for all 256 gray levels crossed with all 256 alpha levels is in `ColorConvertedBitmapContractTests`. The workflow enables these Windows-only comparisons with `RPF_WPF_ICC_GRID_REFERENCE=1`.
