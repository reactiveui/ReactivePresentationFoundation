// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme styles of <see cref="Label"/> and <see cref="UserControl"/> and the content source of a content presenter.</summary>
[NotInParallel]
public sealed class Aero2ContentThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The padding the theme gives a label.</summary>
    private const double LabelPadding = 5;

    /// <summary>The name of the header presenter.</summary>
    private const string HeaderName = "headerPresenter";

    /// <summary>The name of the content presenter.</summary>
    private const string BodyName = "bodyPresenter";

    /// <summary>The content of the headered control of the content source test.</summary>
    private const string BodyContent = "body";

    /// <summary>The side of a label that has the content and the padding on both sides.</summary>
    private const double Extent = ContentSize + (2 * LabelPadding);

    /// <summary>A label has a border holding a content presenter that recognizes access keys, and the values of the theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LabelHasTheBorderAndThePresenter()
    {
        var content = CreateContent();
        var label = new Label { Content = content };
        _ = label.ApplyTemplate();
        await Assert.That(DependencyPropertyHelper.GetValueSource(label, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var border = (Border)VisualTreeHelper.GetChild(label, 0);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Padding).IsEqualTo(new(LabelPadding));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(border, 0);
        await Assert.That(presenter.RecognizesAccessKey).IsTrue();
        await Assert.That(presenter.Content).IsSameReferenceAs(content);
        await Assert.That(presenter.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(presenter.VerticalAlignment).IsEqualTo(VerticalAlignment.Top);
        await Assert.That(label.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(label.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(label.Focusable).IsFalse();
    }

    /// <summary>A disabled label takes the gray text color of the system; enabling it restores the text color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledLabelHasTheGrayTextBrush()
    {
        var label = new Label { Content = CreateContent() };
        _ = label.ApplyTemplate();
        label.IsEnabled = false;
        await Assert.That(label.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
        label.IsEnabled = true;
        await Assert.That(label.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
    }

    /// <summary>A label measures its content plus its padding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LabelMeasuresContentAndPadding()
    {
        var label = new Label { Content = CreateContent() };
        label.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(label.DesiredSize).IsEqualTo(new(Extent, Extent));
    }

    /// <summary>A user control has a border holding a presenter whose alignments follow the content alignments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UserControlHasTheBorderAndThePresenter()
    {
        var content = CreateContent();
        var control = new UserControl { Content = content, Padding = new(1), HorizontalContentAlignment = HorizontalAlignment.Right };
        _ = control.ApplyTemplate();
        var border = (Border)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(border.Padding).IsEqualTo(new(1));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(border, 0);
        await Assert.That(presenter.Content).IsSameReferenceAs(content);
        await Assert.That(presenter.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(presenter.RecognizesAccessKey).IsFalse();
    }

    /// <summary>A presenter with the content source Header presents the header of a headered control, and follows its changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentSourceHeaderPresentsTheHeader()
    {
        var headerFactory = new FrameworkElementFactory(typeof(ContentPresenter), HeaderName);
        headerFactory.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        var bodyFactory = new FrameworkElementFactory(typeof(ContentPresenter), BodyName);
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.AppendChild(headerFactory);
        panel.AppendChild(bodyFactory);
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(StackPanel));
        var control = new HeaderedContentControl { Header = "head", Content = BodyContent, Template = new(typeof(HeaderedContentControl)) { VisualTree = panel } };
        _ = control.ApplyTemplate();
        var headerPresenter = (ContentPresenter)control.Template!.FindName(HeaderName, control)!;
        var bodyPresenter = (ContentPresenter)control.Template!.FindName(BodyName, control)!;
        await Assert.That(headerPresenter.Content).IsEqualTo("head");
        await Assert.That(bodyPresenter.Content).IsEqualTo(BodyContent);
        control.Header = "changed";
        await Assert.That(headerPresenter.Content).IsEqualTo("changed");
        await Assert.That(bodyPresenter.Content).IsEqualTo(BodyContent);
    }

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };
}
#endif
