// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks the styles of the PresentationUI assembly in native windows.</summary>
[NotInParallel]
public sealed class MacPresentationUINativeTests
{
    /// <summary>The size of the window.</summary>
    private const int Size = 320;

    /// <summary>The viewer styles of PresentationUI apply to shown document viewers, and their tool bars and pages are drawn.</summary>
    /// <param name="name">The name of the style.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PUIFlowDocumentReader")]
    [Arguments("PUIFlowDocumentPageViewer")]
    [Arguments("PUIFlowDocumentScrollViewer")]
    public async Task StylesApplyAndRender(string name)
    {
        var result = await AppKitThread.RunAsync(() =>
        {
            _ = WpfSession.Application;
            var document = new FlowDocument(new Paragraph(new Run("PresentationUI")));
            Control viewer = name switch
            {
                "PUIFlowDocumentReader" => new FlowDocumentReader { Document = document },
                "PUIFlowDocumentPageViewer" => new FlowDocumentPageViewer { Document = document },
                _ => new FlowDocumentScrollViewer { Document = document },
            };
            viewer.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(PresentationUIStyleResources), name));
            var window = new Window { Title = name, Width = Size, Height = Size, Background = Brushes.White, Content = viewer };
            try
            {
                _ = WpfSession.Show(window);
                return (Style: viewer.Style?.TargetType == viewer.GetType(), Template: viewer.Template is not null, Children: VisualTreeHelper.GetChildrenCount(viewer), Colors: CountColors(window));
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.Style).IsTrue();
        await Assert.That(result.Template).IsTrue();
        await Assert.That(result.Children).IsGreaterThan(0);
        await Assert.That(result.Colors).IsGreaterThan(1);
    }

    /// <summary>Renders a window and counts its colors.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The number of colors.</returns>
    private static int CountColors(Window window)
    {
        const double Dpi = 96;
        var bitmap = new RenderTargetBitmap(Size, Size, Dpi, Dpi, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var pixels = new int[Size * Size];
        bitmap.CopyPixels(pixels, Size * sizeof(int), 0);
        return new HashSet<int>(pixels).Count;
    }
}
