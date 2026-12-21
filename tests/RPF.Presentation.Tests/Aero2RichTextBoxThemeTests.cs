// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme style of <see cref="RichTextBox"/> from the Aero2 theme dictionary: the template tree, the values, the triggers, the style of the document and the drawing.</summary>
[NotInParallel]
public sealed class Aero2RichTextBoxThemeTests
{
    /// <summary>The name of the border of the template.</summary>
    private const string BorderName = "border";

    /// <summary>The name of the scroll viewer that hosts the document.</summary>
    private const string HostName = "PART_ContentHost";

    /// <summary>The border color of a rich text box.</summary>
    private const string NormalBorder = "#FFABADB3";

    /// <summary>The border color of a rich text box under the mouse.</summary>
    private const string HoverBorder = "#FF7EB4EA";

    /// <summary>The minimum width that the style gives a rich text box.</summary>
    private const double MinimumWidth = 10;

    /// <summary>The opacity of a disabled rich text box.</summary>
    private const double DisabledOpacity = 0.56;

    /// <summary>The position of a point inside a rich text box.</summary>
    private const double Inside = 5;

    /// <summary>The width of the hosted controls.</summary>
    private const double Width = 120;

    /// <summary>The height of the hosted controls.</summary>
    private const double Height = 40;

    /// <summary>The border thickness of the rich text box.</summary>
    private static readonly Thickness UnitBorder = new(1);

    /// <summary>The theme style of the dictionary is the default style of the rich text box.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyIsTheTypeAndTheThemeStyleApplies()
    {
        var box = HostBox(new RichTextBox());
        await Assert.That(DependencyPropertyHelper.GetValueSource(box, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(DependencyPropertyHelper.GetValueSource(box, FrameworkElement.MinWidthProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
    }

    /// <summary>The template of a rich text box is a border around a scroll viewer without scroll bars, which holds the view of the document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateIsABorderAroundTheContentHost()
    {
        var box = HostBox(new RichTextBox());
        await Assert.That(VisualTreeHelper.GetChildrenCount(box)).IsEqualTo(1);
        var border = (Border)VisualTreeHelper.GetChild(box, 0);
        var host = (ScrollViewer)border.Child;
        await Assert.That(border.Name).IsEqualTo(BorderName);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Background).IsSameReferenceAs(box.Background);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(box.BorderBrush);
        await Assert.That(border.BorderThickness).IsEqualTo(UnitBorder);
        await Assert.That(host.Name).IsEqualTo(HostName);
        await Assert.That(host.Focusable).IsFalse();
        await Assert.That(host.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Hidden);
        await Assert.That(host.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Hidden);
        await Assert.That(host.Content).IsNotNull();
    }

    /// <summary>The style gives the rich text box the values of the style of the text box base and a minimum width.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var box = HostBox(new RichTextBox());
        await Assert.That(box.MinWidth).IsEqualTo(MinimumWidth);
        await Assert.That(box.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(box.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(box.BorderBrush)).IsEqualTo(NormalBorder);
        await Assert.That(box.BorderThickness).IsEqualTo(UnitBorder);
        await Assert.That(box.FocusVisualStyle).IsNull();
        await Assert.That(box.AllowDrop).IsTrue();
        await Assert.That(KeyboardNavigation.GetTabNavigation(box)).IsEqualTo(KeyboardNavigationMode.None);
        await Assert.That(ScrollViewer.GetPanningMode(box)).IsEqualTo(PanningMode.VerticalFirst);
    }

    /// <summary>The nested style of the flow document makes the document ignore its own theme style, from the style and not from the editor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentTakesTheNestedStyle()
    {
        var box = HostBox(new RichTextBox());
        var theme = (Style)box.FindResource(typeof(RichTextBox));
        var nested = (Style)theme.Resources[typeof(FlowDocument)];
        await Assert.That(box.Document.OverridesDefaultStyle).IsTrue();
        await Assert.That(box.Document.ReadLocalValue(FrameworkContentElement.OverridesDefaultStyleProperty)).IsEqualTo(DependencyProperty.UnsetValue);
        await Assert.That(nested.TargetType).IsEqualTo(typeof(FlowDocument));
        await Assert.That(box.Document.Style).IsSameReferenceAs(nested);
    }

    /// <summary>The nested style of the document leaves the document without the justified alignment and the document font of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentHasNoThemeFormatting()
    {
        var box = HostBox(new RichTextBox());
        await Assert.That(box.Document.TextAlignment).IsEqualTo(TextAlignment.Left);
        await Assert.That(box.Document.FontSize).IsEqualTo(box.FontSize);
    }

    /// <summary>The implicit document uses the editor default until a document size is supplied.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentTracksEditorMetadataWithoutOverridingLocalSize()
    {
        const double LocalSize = 12;
        var editor = HostBox(new SizedEditor());
        await Assert.That(editor.FontSize).IsEqualTo(SizedEditor.DefaultSize);
        await Assert.That(editor.Document.FontSize).IsEqualTo(SizedEditor.DefaultSize);
        editor.Document.FontSize = LocalSize;
        await Assert.That(editor.Document.FontSize).IsEqualTo(LocalSize);
        editor.Document.ClearValue(FlowDocument.FontSizeProperty);
        await Assert.That(editor.Document.FontSize).IsEqualTo(SizedEditor.DefaultSize);
    }

    /// <summary>A disabled rich text box dims its border, and the mouse over state changes the color of its border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TriggersChangeTheBorderOfTheTemplate()
    {
        var box = HostBox(new RichTextBox());
        var border = Aero2ButtonThemeTests.Part<Border>(box, BorderName);
        box.IsEnabled = false;
        var disabled = border.Opacity;
        box.IsEnabled = true;
        box.DispatchPointerMoved(new(Inside, Inside));
        var hover = Aero2ButtonThemeTests.ColorOf(border.BorderBrush);
        box.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(Inside, Inside));
        var normal = Aero2ButtonThemeTests.ColorOf(border.BorderBrush);
        await Assert.That(disabled).IsEqualTo(DisabledOpacity);
        await Assert.That(hover).IsEqualTo(HoverBorder);
        await Assert.That(normal).IsEqualTo(NormalBorder);
    }

    /// <summary>A rich text box draws the border and the background of its template, and not itself: the document shows through the view.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RendersTheBorderOfItsTemplateAndTheDocumentInTheView()
    {
        var box = HostBox(new RichTextBox(new FlowDocument(new Paragraph(new Run("x")))));
        using var own = new DrawingRecorder();
        box.RenderDrawing(own);
        var border = Aero2ButtonThemeTests.Record(Aero2ButtonThemeTests.Part<Border>(box, BorderName));
        using var shown = new DrawingRecorder();
        RichTextBoxTestViews.RenderView(box, shown);
        var texts = 0;
        foreach (var command in shown.Commands)
        {
            if (command is FormattedTextDrawCommand)
            {
                texts++;
            }
        }

        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(border.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.WindowBrush));
        await Assert.That(border.Pen).IsEqualTo(NormalBorder);
        await Assert.That(border.Thickness).IsEqualTo(1.0);
        await Assert.That(texts).IsEqualTo(1);
    }

    /// <summary>Puts a control in a panel, which activates its theme template, and lays it out with a text measurer.</summary>
    /// <typeparam name="T">The control type.</typeparam>
    /// <param name="control">The control.</param>
    /// <returns>The same control, laid out.</returns>
    private static T HostBox<T>(T control)
        where T : Control
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        control.Width = Width;
        control.Height = Height;
        _ = Aero2ButtonThemeTests.Host(control);
        control.Measure(new(Width, Height));
        control.Arrange(new(0, 0, Width, Height));
        control.UpdateLayout();
        return control;
    }

    /// <summary>An editor with a distinct desktop font default.</summary>
    private sealed class SizedEditor : RichTextBox
    {
        /// <summary>The simulated desktop size.</summary>
        internal const double DefaultSize = 19;

        /// <summary>Initializes static members of the <see cref="SizedEditor"/> class.</summary>
        static SizedEditor() => FontSizeProperty.OverrideMetadata(
            typeof(SizedEditor),
            new FrameworkPropertyMetadata(DefaultSize, FrameworkPropertyMetadataOptions.Inherits, null, static (_, value) => value));
    }
}
#endif
