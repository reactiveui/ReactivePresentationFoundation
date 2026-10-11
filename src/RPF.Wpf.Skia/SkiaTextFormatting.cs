namespace RPF.Wpf.Skia;

public sealed class SkiaTextMeasurer : ITextMeasurer
{
    public Size Measure(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fontSize);
        using var font = new SKFont(SkiaFontProvider.Default, (float)fontSize);
        return new Size(font.MeasureText(text), font.Spacing);
    }
}
