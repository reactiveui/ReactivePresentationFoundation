# Typography

The `Typography` attached properties of a `TextBlock` and of its inlines are compiled into OpenType features and passed to HarfBuzz.

- `TypographyFeatures.Compile` (`src/RPF.PresentationFramework/Documents/TypographyFeatures.cs`) is ported from `CreateDWriteFontFeatures` in
  dotnet/wpf v11.0.0 `PresentationCore/MS/internal/TextFormatting/LineServicesRun.cs`: ligatures (`liga`, `clig`, `dlig`, `hlig`), contextual and
  stylistic alternates (`calt`, `salt=n`, `nalt=n`), swashes (`swsh=n`, `cswh=n`), kerning (`kern`), capitals (`smcp`, `c2sc`, `pcap`, `c2pc`, `titl`,
  `unic`), case-sensitive forms (`case`), capital spacing (`cpsp`), numeral style and alignment (`lnum`, `onum`, `pnum`, `tnum`), fractions (`frac`,
  `afrc`), slashed zero (`zero`), mathematical Greek (`mgrk`), variants (`sups`, `subs`, `sinf`, `ordn`, `ruby`), stylistic sets (`ss01` to `ss20`),
  historical forms (`hist`), East Asian widths, languages and expert forms.
- As in WPF, a feature is only added to enable it. Setting `Kerning` or `StandardLigatures` to false adds nothing and does not turn off a feature the
  shaper applies by default. The default typography compiles to no feature list, so default text shapes and caches exactly as before.
- The features travel in `RPF.Media.TextShapingOptions` (comma-separated HarfBuzz feature strings, together with the run direction) to the backend:
  `SkiaTextMeasurer` implements `RPF.Media.ITextRunShaper`, and `SkiaFeatureShaper` shapes with a HarfBuzz font made like `SKShaper`'s, because
  `SKShaper` cannot pass features. The shaping cache keys include the features.
- The typography properties now affect measure and render, as in WPF.
- `TextElement.FontStretch` already selects the font width through `SkiaFontProvider`; it was not changed.

Not done: typography of `TextBox`, `RichTextBox` and `FormattedText` (WPF's `FormattedText` has no typography either), and features that WPF applies
through other paths (`EastAsianLanguage` and widths are compiled but not tested because no installed font has them).

Verified on Linux with the installed Inter, Carlito and DejaVu Sans fonts. Not verified on Windows or macOS.
