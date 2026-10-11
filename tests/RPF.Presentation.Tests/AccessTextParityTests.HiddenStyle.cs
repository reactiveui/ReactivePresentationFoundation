// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks formatting and transfer of the exposed private mnemonic scope.</summary>
public sealed partial class AccessTextParityTests
{
    /// <summary>The native private scope font size.</summary>
    private const double HiddenFontSize = 40;

    /// <summary>The native physical effect offset in x_Az.</summary>
    private const int HiddenEffectOffset = 3;

    /// <summary>Checks private formatting on glyphs and its refresh after initial layout.</summary>
    /// <param name="effects">Whether a private foreground effect is active.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PrivateMnemonicFormattingControlsRenderedGlyph(bool effects)
    {
        var control = new AccessText { Text = "x_Az" };
        var renderer = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var outer = (Run)renderer.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetPositionAtOffset(1)!.GetAdjacentElement(LogicalDirection.Forward)!;
        LayoutMnemonic(control);
        hidden.FontSize = HiddenFontSize;
        hidden.Foreground = Brushes.Red;
        hidden.TextDecorations = TextDecorations.Strikethrough;
        if (effects)
        {
            hidden.TextEffects = [new TextEffect { Foreground = Brushes.Blue, PositionStart = HiddenEffectOffset, PositionCount = 1 }];
        }

        LayoutMnemonic(control);
        await Assert.That(renderer.IsMeasureValid).IsFalse();
        control.UpdateLayout();
        await Assert.That(renderer.IsMeasureValid).IsTrue();
        using var drawing = new DrawingRecorder();
        renderer.RenderDrawing(drawing);
        FormattedText? key = null;
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand { Text.Text: "A" } glyph)
            {
                key = glyph.Text;
            }
        }

        await Assert.That(key).IsNotNull();
        await Assert.That(key!.FontSize).IsEqualTo(HiddenFontSize);
        await Assert.That(key.Foreground).IsSameReferenceAs(effects ? Brushes.Blue : Brushes.Red);
        await Assert.That(CountUnderlineStrokes(renderer)).IsEqualTo(AppendedRunCount);
        await Assert.That(outer.Text).IsEqualTo("x_Az");
    }

    /// <summary>Checks transferring the captured mnemonic to a second host.</summary>
    /// <param name="sourceCues">Whether the original host displays keyboard cues.</param>
    /// <param name="targetCues">Whether the receiving host displays keyboard cues.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PrivateMnemonicCanMoveToAnotherAccessText(bool sourceCues, bool targetCues)
    {
        var source = new AccessText { Text = "_A" };
        var cues = (DependencyProperty)typeof(System.Windows.Input.KeyboardNavigation)
            .GetField("ShowKeyboardCuesProperty", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        source.SetValue(cues, sourceCues);
        var sourceRenderer = (TextBlock)VisualTreeHelper.GetChild(source, 0);
        var outer = (Run)sourceRenderer.Inlines.FirstInline;
        var hidden = (Run)outer.ContentStart.GetAdjacentElement(LogicalDirection.Forward)!;
        var target = new AccessText { Text = "q" };
        target.SetValue(cues, targetCues);
        var targetRenderer = (TextBlock)VisualTreeHelper.GetChild(target, 0);
        LayoutMnemonic(source);
        await Assert.That(CountUnderlineStrokes(sourceRenderer)).IsEqualTo(sourceCues ? AppendedRunCount : 0);
        ((IAddChild)target).AddChild(hidden);
        LayoutMnemonic(source);
        LayoutMnemonic(target);
        await Assert.That(sourceRenderer.IsMeasureValid).IsFalse();
        source.UpdateLayout();
        target.UpdateLayout();
        await Assert.That(sourceRenderer.IsMeasureValid).IsTrue();
        await Assert.That(VisibleMnemonicText(sourceRenderer)).IsEqualTo(string.Empty);
        await Assert.That(VisibleMnemonicText(targetRenderer)).IsEqualTo("qA");
        await Assert.That(outer.Text).IsEqualTo(string.Empty);
        await Assert.That(source.AccessKey).IsEqualTo('A');
        await Assert.That(hidden.Parent).IsSameReferenceAs(target);
        await Assert.That(CountUnderlineStrokes(sourceRenderer)).IsEqualTo(0);
        await Assert.That(CountUnderlineStrokes(targetRenderer)).IsEqualTo(targetCues ? AppendedRunCount : 0);
        target.SetValue(cues, !targetCues);
        LayoutMnemonic(target);
        target.UpdateLayout();
        await Assert.That(CountUnderlineStrokes(targetRenderer)).IsEqualTo(targetCues ? 0 : AppendedRunCount);
    }

    /// <summary>Gets visible glyph text while omitting native empty-line placeholders.</summary>
    /// <param name="renderer">The text renderer.</param>
    /// <returns>The visible glyph characters.</returns>
    private static string VisibleMnemonicText(TextBlock renderer)
    {
        using var drawing = new DrawingRecorder();
        renderer.RenderDrawing(drawing);
        var text = new StringBuilder();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand glyph)
            {
                _ = text.Append(glyph.Text.Text.Replace("\u200b", string.Empty, StringComparison.Ordinal));
            }
        }

        return text.ToString();
    }
}
