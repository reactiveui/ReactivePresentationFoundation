// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual mnemonic drawing against genuine WPF glyph observations.</summary>
public sealed partial class AccessTextParityTests
{
    /// <summary>Provides enough room to avoid text wrapping or clipping.</summary>
    private const double DrawingExtent = 1000;

    /// <summary>Checks marker omission independently of the exposed logical text.</summary>
    /// <param name="source">The mnemonic source text.</param>
    /// <param name="logical">The retained logical text.</param>
    /// <param name="drawn">The actual glyph text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("_A", "_A", "A")]
    [Arguments("__A", "_A", "_A")]
    [Arguments("A_B", "A_B", "AB")]
    [Arguments("A_B_C", "A_B_C", "AB_C")]
    [Arguments("___A", "__A", "_A")]
    public async Task DrawingOmitsOnlyTheMnemonicMarker(string source, string logical, string drawn)
    {
        var control = new AccessText { Text = source };
        var renderer = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        LayoutMnemonic(control);
        using var recording = new DrawingRecorder();
        renderer.RenderDrawing(recording);
        var text = new StringBuilder();
        foreach (var command in recording.Commands)
        {
            if (command is FormattedTextDrawCommand glyph)
            {
                _ = text.Append(glyph.Text.Text);
            }
        }

        await Assert.That(text.ToString()).IsEqualTo(drawn);
        await Assert.That(new TextRange(renderer.ContentStart, renderer.ContentEnd).Text).IsEqualTo(logical);
        await Assert.That(renderer.Inlines.Count).IsEqualTo(1);
        await Assert.That(renderer.Inlines.FirstInline.Parent).IsSameReferenceAs(control);
    }

    /// <summary>Checks that inherited cues underline only mnemonic content and invalidate prior drawing.</summary>
    /// <param name="source">The source text.</param>
    /// <param name="expected">The number of visible underline strokes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Prefix_A_suffix", 2)]
    [Arguments("Prefix__A_suffix", 2)]
    [Arguments("__A", 0)]
    public async Task KeyboardCuesRefreshOnlyMnemonicUnderlines(string source, int expected)
    {
        var control = new AccessText { Text = source };
        var renderer = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var cues = (DependencyProperty)typeof(KeyboardNavigation).GetField("ShowKeyboardCuesProperty", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        LayoutMnemonic(control);
        await Assert.That(CountUnderlineStrokes(renderer)).IsEqualTo(0);
        control.SetValue(cues, true);
        LayoutMnemonic(control);
        await Assert.That(CountUnderlineStrokes(renderer)).IsEqualTo(expected);
        control.SetValue(cues, false);
        LayoutMnemonic(control);
        await Assert.That(CountUnderlineStrokes(renderer)).IsEqualTo(0);
    }

    /// <summary>Measures and arranges the composed text drawing.</summary>
    /// <param name="control">The mnemonic host.</param>
    private static void LayoutMnemonic(AccessText control)
    {
        control.Measure(new(DrawingExtent, DrawingExtent));
        control.Arrange(new(control.DesiredSize));
    }

    /// <summary>Counts painted underline geometry independently of glyph commands.</summary>
    /// <param name="renderer">The composed text renderer.</param>
    /// <returns>The number of underline strokes.</returns>
    private static int CountUnderlineStrokes(TextBlock renderer)
    {
        using var recording = new DrawingRecorder();
        renderer.RenderDrawing(recording);
        var count = 0;
        foreach (var command in recording.Commands)
        {
            if (command is RectangleDrawCommand or GeometryDrawCommand)
            {
                count++;
            }
        }

        return count;
    }
}
