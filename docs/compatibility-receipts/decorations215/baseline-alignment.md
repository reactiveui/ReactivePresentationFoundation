# Inline.BaselineAlignment property contract

Added the WPF public static readonly dependency-property field and public enum property on Inline. Registration uses Inline ownership, Baseline as the default, AffectsParentMeasure metadata without inheritance, and validation accepting exactly the eight defined alignments.

Reference: [pinned WPF Inline.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Inline.cs).

On this Linux machine, strict net10.0 PresentationFramework and Presentation test builds passed with zero warnings/errors. All 14 TextBlockBaselineAlignmentPropertyTests cases passed, with zero failures/skips. Cases verify owner/type/default/metadata, every valid value, rejection of four invalid values without changing existing state, and independent nested values.

This section establishes the property contract only. TextBlock does not yet apply its value to glyph or embedded-element placement. Line ascent/descent calculation and the eight alignment layout paths remain required before claiming rendering parity.
