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
using TUnit.Core.Executors;

namespace AccessTextOracle;

/// <summary>Distinguishes the public inline representation from mnemonic glyph rendering.</summary>
[STAThreadExecutor]
public sealed class AccessTextMnemonicDrawingTests
{
    /// <summary>Defines the font size for the drawing observations.</summary>
    private const double ProbeFontSize = 20;

    /// <summary>Defines enough layout space to avoid truncation.</summary>
    private const double ProbeExtent = 300;

    /// <summary>Checks mnemonic removal and cue underlines without changing exposed logical runs.</summary>
    /// <param name="text">The original access text.</param>
    /// <param name="logicalText">The externally visible Run text after escape handling.</param>
    /// <param name="physicalPrefix">The first physical text run before the mnemonic content.</param>
    /// <param name="renderedText">The concatenated glyph characters.</param>
    /// <param name="showCues">Whether access key cues are visible.</param>
    /// <param name="geometryCount">The observed underline geometry count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("_A", "_A", "", "A", false, 0)]
    [Arguments("_A", "_A", "", "A", true, 2)]
    [Arguments("__A", "_A", "_A", "_A", false, 0)]
    [Arguments("__A", "_A", "_A", "_A", true, 0)]
    [Arguments("A_B", "A_B", "A", "AB", false, 0)]
    [Arguments("A_B", "A_B", "A", "AB", true, 2)]
    [Arguments("A_B_C", "A_B_C", "A", "AB_C", false, 0)]
    [Arguments("A_B_C", "A_B_C", "A", "AB_C", true, 2)]
    [Arguments("___A", "__A", "_", "_A", false, 0)]
    [Arguments("___A", "__A", "_", "_A", true, 2)]
    public async Task DrawingRemovesOnlyMnemonicMarkerAndAddsCueGeometry(string text, string logicalText, string physicalPrefix, string renderedText, bool showCues, int geometryCount)
    {
        var control = new AccessText { Text = text, FontSize = ProbeFontSize };
        var cuesProperty = (DependencyProperty)typeof(KeyboardNavigation).GetField("ShowKeyboardCuesProperty", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        control.SetValue(cuesProperty, showCues);
        control.Measure(new(ProbeExtent, ProbeExtent));
        control.Arrange(new(0, 0, ProbeExtent, ProbeExtent));
        control.UpdateLayout();
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(child.Inlines.Count).IsEqualTo(1);
        var run = (Run)child.Inlines.FirstInline;
        await Assert.That(run.Text).IsEqualTo(logicalText);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(logicalText);
        await Assert.That(run.ContentStart.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(physicalPrefix);
        await Assert.That(run.Parent).IsSameReferenceAs(control);
        await Assert.That(run.Style).IsNull();
        await Assert.That(run.TextDecorations.Count).IsEqualTo(0);
        var characters = new StringBuilder();
        var actualGeometry = CollectDrawing(VisualTreeHelper.GetDrawing(child), characters);
        await Assert.That(characters.ToString()).IsEqualTo(renderedText);
        await Assert.That(actualGeometry).IsEqualTo(geometryCount);
    }

    /// <summary>Collects glyph characters and counts actual underline geometries.</summary>
    /// <param name="drawing">The public drawing graph.</param>
    /// <param name="characters">The glyph character destination.</param>
    /// <returns>The number of geometry drawings.</returns>
    private static int CollectDrawing(Drawing? drawing, StringBuilder characters)
    {
        if (drawing is GlyphRunDrawing glyph)
        {
            foreach (var character in glyph.GlyphRun.Characters)
            {
                _ = characters.Append(character);
            }
        }
        else if (drawing is DrawingGroup group)
        {
            var count = 0;
            foreach (var child in group.Children)
            {
                count += CollectDrawing(child, characters);
            }

            return count;
        }
        else if (drawing is GeometryDrawing)
        {
            return 1;
        }

        return 0;
    }
}
