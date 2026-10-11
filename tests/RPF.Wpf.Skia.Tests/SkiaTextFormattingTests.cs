namespace RPF.Wpf.Skia.Tests;

public sealed class SkiaTextMeasurerTests
{
    [Test]
    public async Task MeasureLongTextIsWiderThanShortText()
    {
        var measurer = new SkiaTextMeasurer();
        var shortSize = measurer.Measure("A", 16);
        var longSize = measurer.Measure("AAAA", 16);
        await Assert.That(longSize.Width).IsGreaterThan(shortSize.Width);
        await Assert.That(shortSize.Height).IsGreaterThan(0);
    }

    [Test]
    public async Task MeasureLargerFontIncreasesHeight()
    {
        var measurer = new SkiaTextMeasurer();
        await Assert.That(measurer.Measure("Text", 24).Height).IsGreaterThan(measurer.Measure("Text", 12).Height);
    }
}

