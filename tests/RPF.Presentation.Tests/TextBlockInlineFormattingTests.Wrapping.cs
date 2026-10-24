// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks styled inline line construction without native font dependencies.</summary>
public sealed partial class TextBlockInlineFormattingTests
{
    /// <summary>The two visible fragments in the wrapping-width case.</summary>
    private const int ExpectedTwoCommandCount = 2;

    /// <summary>Wraps supplementary characters and combining sequences as complete text elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapPreservesGraphemesAcrossAdjacentRunBoundaries()
    {
        const string Content = "Ae\u0301😀B";
        const int LineCount = 4;
        var target = new TextBlock { FontSize = SmallSize, TextWrapping = TextWrapping.Wrap };
        target.Inlines.Add(new Run("Ae"));
        target.Inlines.Add(new Run("\u0301😀B"));
        Layout(target, SmallSize);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(LineCount);
        await Assert.That(ConcatenateText(commands)).IsEqualTo(Content);
        await Assert.That(commands[0].Text.Text).IsEqualTo("A");
        await Assert.That(commands[1].Text.Text).IsEqualTo("e\u0301");
        await Assert.That(commands[2].Text.Text).IsEqualTo("😀");
        await Assert.That(commands[3].Text.Text).IsEqualTo("B");
        await Assert.That(target.DesiredSize.Width).IsEqualTo(SmallSize);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LineCount * SmallSize);
        for (var index = 1; index < commands.Count; index++)
        {
            await Assert.That(commands[index].Origin.Y).IsGreaterThan(commands[index - 1].Origin.Y);
        }
    }

    /// <summary>Uses inline sizes when deciding whether the next fragment fits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapUsesEffectiveInlineSizeAndWeight()
    {
        const double Width = 30;
        var target = new TextBlock { FontSize = SmallSize, TextWrapping = TextWrapping.Wrap };
        target.Inlines.Add(new Run("A"));
        target.Inlines.Add(new Run("B") { FontSize = LargeSize, FontWeight = FontWeights.Bold });
        Layout(target, Width);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedTwoCommandCount);
        await Assert.That(commands[0].Text.Text).IsEqualTo("A");
        await Assert.That(commands[1].Text.Text).IsEqualTo("B");
        await Assert.That(commands[1].Text.FontSize).IsEqualTo(LargeSize);
        await Assert.That(commands[1].Text.Typeface.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(commands[1].Origin.X).IsEqualTo(0.0);
        await Assert.That(commands[1].Origin.Y).IsGreaterThan(commands[0].Origin.Y);
    }

    /// <summary>Advances explicit and empty lines after the tallest preceding inline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedSizeLineBreaksPreserveFollowingTextAndEmptyLineHeight()
    {
        var target = new TextBlock { FontSize = SmallSize };
        target.Inlines.Add(new Run("A") { FontSize = LargeSize });
        target.Inlines.Add(new Run("B"));
        target.Inlines.Add(new LineBreak());
        target.Inlines.Add(new LineBreak());
        target.Inlines.Add(new Run("C"));
        Layout(target);
        var allCommands = Draw(target);
        var commands = new List<FormattedTextDrawCommand>();
        foreach (var command in allCommands)
        {
            if (command.Text.Text.Length != 0)
            {
                commands.Add(command);
            }
        }

        await Assert.That(ConcatenateText(commands)).IsEqualTo("ABC");
        await Assert.That(commands[2].Origin.Y).IsGreaterThanOrEqualTo(LargeSize + SmallSize);
        await Assert.That(commands[2].Origin.X).IsEqualTo(0.0);
        await Assert.That(target.DesiredSize.Height).IsGreaterThanOrEqualTo(LargeSize + SmallSize + SmallSize);
    }

    /// <summary>Aligns differently sized fragments using measured ascent rather than their top edges.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedFontSizesShareTheMeasuredBaseline()
    {
        var target = new TextBlock { FontSize = SmallSize };
        target.Inlines.Add(new Run("A"));
        target.Inlines.Add(new Run("B") { FontSize = LargeSize });
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedTwoCommandCount);
        await Assert.That(commands[0].Origin.Y).IsGreaterThan(commands[1].Origin.Y);
        await Assert.That(commands[0].Origin.Y + commands[0].Text.Baseline).IsEqualTo(commands[1].Origin.Y + commands[1].Text.Baseline);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeSize);
    }

    /// <summary>Combines formatted command text in drawing order.</summary>
    /// <param name="commands">The commands to combine.</param>
    /// <returns>The combined text.</returns>
    private static string ConcatenateText(IEnumerable<FormattedTextDrawCommand> commands)
    {
        var text = new System.Text.StringBuilder();
        foreach (var command in commands)
        {
            _ = text.Append(command.Text.Text);
        }

        return text.ToString();
    }
}
