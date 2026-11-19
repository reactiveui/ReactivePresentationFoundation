// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks that a <see cref="Hyperlink"/> takes the style of the Aero2 theme by itself, and that the triggers of that style (the red link under
/// the mouse, the gray disabled link and the hand cursor) follow the mouse and the enabled state of the link.
/// </summary>
[NotInParallel]
public sealed class HyperlinkThemeStyleTests
{
    /// <summary>A hyperlink in a document has the hot track color, an underline and the hand cursor from the theme style, in the theme layer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HyperlinkTakesTheThemeStyle()
    {
        var link = CreateLink();
        await Assert.That(link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
        await Assert.That(DependencyPropertyHelper.GetValueSource(link, TextElement.ForegroundProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(link.TextDecorations.Count).IsEqualTo(1);
        await Assert.That(link.TextDecorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
        await Assert.That(link.Cursor).IsEqualTo(Cursors.Hand);
    }

    /// <summary>The link is red while the mouse is over it and high contrast is off, and has its hot track color again when the mouse leaves.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LinkIsRedUnderTheMouse()
    {
        var link = CreateLink();
        ContentThemeProbe.PlaceMouse(link, true);
        await Assert.That(link.Foreground).IsSameReferenceAs(Brushes.Red);
        ContentThemeProbe.PlaceMouse(link, false);
        await Assert.That(link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
    }

    /// <summary>A disabled link is gray and has no hand cursor, and an enabled one gets both back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledLinkIsGrayWithoutTheHandCursor()
    {
        var link = CreateLink();
        link.IsEnabled = false;
        await Assert.That(link.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(link.Cursor).IsNotEqualTo(Cursors.Hand);
        link.IsEnabled = true;
        await Assert.That(link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
        await Assert.That(link.Cursor).IsEqualTo(Cursors.Hand);
    }

    /// <summary>A link that overrides the default style has none of the values of the theme style, which is what a link has without a theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LinkThatOverridesTheDefaultStyleHasNoThemeValues()
    {
        var link = new Hyperlink(new Run("link")) { OverridesDefaultStyle = true };
        _ = new FlowDocument(new Paragraph(link));
        ContentThemeProbe.PlaceMouse(link, true);
        await Assert.That(link.Foreground).IsNotSameReferenceAs(SystemColors.HotTrackBrush);
        await Assert.That(link.Foreground).IsNotSameReferenceAs(Brushes.Red);
        await Assert.That(link.TextDecorations.Count).IsEqualTo(0);
        await Assert.That(link.Cursor).IsNotEqualTo(Cursors.Hand);
    }

    /// <summary>A local value of the foreground stays above the trigger of the theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LocalForegroundStaysAboveTheThemeTriggers()
    {
        var link = CreateLink();
        link.Foreground = Brushes.Green;
        ContentThemeProbe.PlaceMouse(link, true);
        await Assert.That(link.Foreground).IsSameReferenceAs(Brushes.Green);
        link.IsEnabled = false;
        await Assert.That(link.Foreground).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Creates a hyperlink in a paragraph of a document, which initializes it.</summary>
    /// <returns>The hyperlink.</returns>
    private static Hyperlink CreateLink()
    {
        var link = new Hyperlink(new Run("link"));
        _ = new FlowDocument(new Paragraph(link));
        return link;
    }
}
#endif
