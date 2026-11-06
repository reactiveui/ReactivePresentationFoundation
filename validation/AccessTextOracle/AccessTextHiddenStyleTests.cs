// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace AccessTextOracle;

/// <summary>Observes formatting on the publicly reachable private mnemonic scope.</summary>
[STAThreadExecutor]
public sealed class AccessTextHiddenStyleTests
{
    /// <summary>The physical mnemonic content offset.</summary>
    private const int KeyOffset = 3;

    /// <summary>The native decoration leaf count.</summary>
    private const int DecorationCount = 2;

    /// <summary>The outer size.</summary>
    private const double OuterFontSize = 20;

    /// <summary>The private size.</summary>
    private const double HiddenFontSize = 40;

    /// <summary>The layout extent.</summary>
    private const double Extent = 500;

    /// <summary>Checks actual glyph style after formatting the hidden run.</summary>
    /// <param name="effects">Whether a private text effect changes glyph foreground.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HiddenStyleChangesRenderedGlyph(bool effects)
    {
        var control = new AccessText { Text = "x_Az", FontSize = OuterFontSize };
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)child.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetPositionAtOffset(1)!.GetAdjacentElement(LogicalDirection.Forward);
        hidden.FontSize = HiddenFontSize;
        hidden.Foreground = Brushes.Red;
        hidden.TextDecorations = System.Windows.TextDecorations.Strikethrough;
        if (effects)
        {
            hidden.TextEffects = [new TextEffect { Foreground = Brushes.Blue, PositionStart = KeyOffset, PositionCount = 1 }];
        }

        Render(control);
        var glyphs = new List<GlyphRunDrawing>(Glyphs(VisualTreeHelper.GetDrawing(child)));
        var key = glyphs[1];
        await Assert.That(Characters(key)).IsEqualTo("A");
        await Assert.That(key.GlyphRun.FontRenderingEmSize).IsEqualTo(HiddenFontSize);
        await Assert.That(key.ForegroundBrush).IsSameReferenceAs(effects ? Brushes.Blue : Brushes.Red);
        await Assert.That(GeometryCount(VisualTreeHelper.GetDrawing(child))).IsEqualTo(DecorationCount);
    }

    /// <summary>Checks transferred private scope ownership and marker rendering.</summary>
    /// <param name="sourceCues">Whether the source displays keyboard cues.</param>
    /// <param name="targetCues">Whether the target displays keyboard cues.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MovingHiddenRunChangesBothRenderingOwners(bool sourceCues, bool targetCues)
    {
        var source = new AccessText { Text = "_A", FontSize = OuterFontSize };
        var cues = (DependencyProperty)typeof(System.Windows.Input.KeyboardNavigation)
            .GetField("ShowKeyboardCuesProperty", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!;
        source.SetValue(cues, sourceCues);
        var sourceChild = (TextBlock)VisualTreeHelper.GetChild(source, 0);
        var outer = (Run)sourceChild.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward);
        var target = new AccessText { Text = "q", FontSize = OuterFontSize };
        target.SetValue(cues, targetCues);
        var targetChild = (TextBlock)VisualTreeHelper.GetChild(target, 0);
        Render(source);
        await Assert.That(GeometryCount(VisualTreeHelper.GetDrawing(sourceChild))).IsEqualTo(sourceCues ? DecorationCount : 0);
        ((System.Windows.Markup.IAddChild)target).AddChild(hidden);
        Render(source);
        Render(target);
        var sourceText = RenderedText(sourceChild);
        var targetText = RenderedText(targetChild);
        await Assert.That(sourceText).IsEqualTo("\u200b\u200b");
        await Assert.That(targetText).IsEqualTo("qA");
        await Assert.That(outer.Text).IsEqualTo(string.Empty);
        await Assert.That(source.AccessKey).IsEqualTo('A');
        await Assert.That(hidden.Parent).IsSameReferenceAs(target);
        await Assert.That(GeometryCount(VisualTreeHelper.GetDrawing(sourceChild))).IsEqualTo(0);
        await Assert.That(GeometryCount(VisualTreeHelper.GetDrawing(targetChild))).IsEqualTo(targetCues ? DecorationCount : 0);
    }

    /// <summary>Lays out the host.</summary>
    /// <param name="control">The host.</param>
    private static void Render(AccessText control)
    {
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
        control.UpdateLayout();
    }

    /// <summary>Enumerates leaf glyphs.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>Glyph drawings.</returns>
    private static IEnumerable<GlyphRunDrawing> Glyphs(Drawing? drawing)
    {
        if (drawing is GlyphRunDrawing glyph)
        {
            yield return glyph;
        }
        else if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                foreach (var leaf in Glyphs(child))
                {
                    yield return leaf;
                }
            }
        }
    }

    /// <summary>Counts geometry leaves.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The leaf count.</returns>
    private static int GeometryCount(Drawing? drawing)
    {
        if (drawing is GeometryDrawing)
        {
            return 1;
        }

        var count = 0;
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                count += GeometryCount(child);
            }
        }

        return count;
    }

    /// <summary>Gets glyph characters.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The characters.</returns>
    private static string Characters(GlyphRunDrawing glyph)
    {
        var text = new System.Text.StringBuilder();
        foreach (var character in glyph.GlyphRun.Characters)
        {
            _ = text.Append(character);
        }

        return text.ToString();
    }

    /// <summary>Gets rendered characters.</summary>
    /// <param name="child">The text block.</param>
    /// <returns>The rendered text.</returns>
    private static string RenderedText(TextBlock child)
    {
        var text = new System.Text.StringBuilder();
        foreach (var glyph in Glyphs(VisualTreeHelper.GetDrawing(child)))
        {
            _ = text.Append(Characters(glyph));
        }

        return text.ToString();
    }
}
