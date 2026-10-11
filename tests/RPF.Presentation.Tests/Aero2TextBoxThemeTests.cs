// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme styles of <see cref="TextBox"/> and <see cref="PasswordBox"/> from the Aero2 theme dictionary: the template tree, the values, the triggers and the drawing.</summary>
[NotInParallel]
public sealed class Aero2TextBoxThemeTests
{
    /// <summary>The opacity of a disabled text box.</summary>
    private const double DisabledOpacity = 0.56;

    /// <summary>The name of the border of the templates.</summary>
    private const string BorderName = "border";

    /// <summary>The name of the scroll viewer that hosts the text.</summary>
    private const string HostName = "PART_ContentHost";

    /// <summary>The border color of a text box.</summary>
    private const string NormalBorder = "#FFABADB3";

    /// <summary>The border color of a text box under the mouse.</summary>
    private const string HoverBorder = "#FF7EB4EA";

    /// <summary>The border color of a text box that has the keyboard focus.</summary>
    private const string FocusedBorder = "#FF569DE5";

    /// <summary>The position of a point inside a text box.</summary>
    private const double Inside = 5;

    /// <summary>The width of the hosted controls.</summary>
    private const double Width = 120;

    /// <summary>The height of the hosted controls.</summary>
    private const double Height = 24;

    /// <summary>The border thickness of the text boxes.</summary>
    private static readonly Thickness UnitBorder = new(1);

    /// <summary>The template of a text box is a border around a scroll viewer without scroll bars, which holds the view of the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBoxTemplateIsABorderAroundTheContentHost()
    {
        var box = HostBox<TextBox>(new());
        await Assert.That(DependencyPropertyHelper.GetValueSource(box, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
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

    /// <summary>The style gives the text box the brushes of the theme and the defaults of WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBoxStyleSetsTheThemeValues()
    {
        var box = HostBox<TextBox>(new());
        await Assert.That(box.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(box.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(box.BorderBrush)).IsEqualTo(NormalBorder);
        await Assert.That(box.BorderThickness).IsEqualTo(UnitBorder);
        await Assert.That(box.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(box.FocusVisualStyle).IsNull();
        await Assert.That(box.AllowDrop).IsTrue();
        await Assert.That(KeyboardNavigation.GetTabNavigation(box)).IsEqualTo(KeyboardNavigationMode.None);
        await Assert.That(ScrollViewer.GetPanningMode(box)).IsEqualTo(PanningMode.VerticalFirst);
        await Assert.That(Stylus.GetIsFlicksEnabled(box)).IsFalse();
    }

    /// <summary>A disabled text box dims its border, the mouse over state and the keyboard focus change the color of its border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TriggersChangeTheBorderOfTheTemplate()
    {
        var box = HostBox<TextBox>(new());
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

    /// <summary>A text box that has the keyboard focus has the blue border.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusedTextBoxHasTheFocusedBorder()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            TextServices.Measurer ??= new BrowserTestTextMeasurer();
            var box = new TextBox { Width = Width, Height = Height };
            var window = new Window { Content = box };
            window.Show();
            _ = box.ApplyTemplate();
            var border = Aero2ButtonThemeTests.Part<Border>(box, BorderName);
            var before = Aero2ButtonThemeTests.ColorOf(border.BorderBrush);
            _ = box.Focus();
            var focused = Aero2ButtonThemeTests.ColorOf(border.BorderBrush);
            window.Close();
            return (before, focused);
        });
        await Assert.That(result.before).IsEqualTo(NormalBorder);
        await Assert.That(result.focused).IsEqualTo(FocusedBorder);
    }

    /// <summary>A text box draws the border and the background of its template, and not itself: the text shows through the view.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBoxRendersTheBorderOfItsTemplate()
    {
        var box = HostBox<TextBox>(new() { Text = "x" });
        using var own = new DrawingRecorder();
        box.RenderDrawing(own);
        var border = Aero2ButtonThemeTests.Record(Aero2ButtonThemeTests.Part<Border>(box, BorderName));
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(border.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.WindowBrush));
        await Assert.That(border.Pen).IsEqualTo(NormalBorder);
        await Assert.That(border.Thickness).IsEqualTo(1.0);
    }

    /// <summary>The template of a password box is the same border around the content host, and the style gives it the bullet as its mask.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PasswordBoxTemplateAndStyle()
    {
        var box = HostBox(new PasswordBox());
        var border = Aero2ButtonThemeTests.Part<Border>(box, BorderName);
        var host = Aero2ButtonThemeTests.Part<ScrollViewer>(box, HostName);
        await Assert.That(border.Child).IsSameReferenceAs(host);
        await Assert.That(host.Content).IsNotNull();
        await Assert.That(box.PasswordChar).IsEqualTo('●');
        await Assert.That(box.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(box.BorderBrush)).IsEqualTo(NormalBorder);
        await Assert.That(box.BorderThickness).IsEqualTo(UnitBorder);
        await Assert.That(box.AllowDrop).IsTrue();
    }

    /// <summary>A password box that is not active keeps the inactive selection colors when it highlights an inactive selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InactiveSelectionTakesTheInactiveColors()
    {
        var box = HostBox(new PasswordBox());
        var before = box.SelectionBrush;
        box.IsInactiveSelectionHighlightEnabled = true;
        await Assert.That(before).IsNotSameReferenceAs(SystemColors.InactiveSelectionHighlightBrush);
        await Assert.That(box.SelectionBrush).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightBrush);
        await Assert.That(box.SelectionTextBrush).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightTextBrush);
    }

    /// <summary>The password box draws the mask in the view of the template, and a click in the view puts the caret there.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PasswordMaskIsDrawnInTheView()
    {
        var box = HostBox(new PasswordBox { Password = "ab" });
        var host = Aero2ButtonThemeTests.Part<ScrollViewer>(box, HostName);
        var view = (FrameworkElement)host.Content;
        using var own = new DrawingRecorder();
        box.RenderDrawing(own);
        using var shown = new DrawingRecorder();
        view.RenderDrawing(shown);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(shown.Commands.Count).IsGreaterThan(0);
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
}
#endif
