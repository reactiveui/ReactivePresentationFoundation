# Portable decoration metrics

`RPF.Media.ITextDecorationMetricsProvider` supplies typed, signed font decoration offsets and nonnegative thicknesses. `TextServices` rejects missing providers and invalid metrics. The Skia provider reads the selected font's native metrics without disposing shared typefaces.

Validation on Linux, net10.0: strict Core, Skia and Media test builds passed with zero warnings/errors; 65 selected Media cases and 132 selected Skia cases passed, including 22 and 10 new metric cases respectively.

The [Skia metric contract](https://github.com/google/skia/blob/main/include/core/SkFontMetrics.h) and individual DirectWrite, FreeType and CoreText implementations differ in their edge/center treatment. Raw signed offsets are retained; no universal half-thickness adjustment is applied. Matched-font positional equivalence with Windows WPF remains unproven. These RPF backend interfaces do not add invented members to WPF namespaces.
