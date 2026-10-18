namespace RPF.Presentation.Tests;

[NotInParallel]
public sealed class ExternalControlTemplateForegroundTests
{
    private const double AvailableExtent = 100;

    [Test]
    public async Task ControlTemplateStringContentInheritsOwnerForeground()
    {
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new DeterministicTextMeasurer();
            var foreground = Brushes.White;
            var button = new Button
            {
                Content = "label",
                Foreground = foreground,
                Template = new ControlTemplate { Factory = static _ => new ContentPresenter() }
            };
            button.Measure(new(AvailableExtent, AvailableExtent));
            var presenter = (ContentPresenter)VisualTreeHelper.GetChild(button, 0);
            var content = (TextBlock)VisualTreeHelper.GetChild(presenter, 0);
            await Assert.That(presenter.Foreground).IsSameReferenceAs(foreground);
            await Assert.That(content.Foreground).IsSameReferenceAs(foreground);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    private sealed class DeterministicTextMeasurer : ITextMeasurer
    {
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
