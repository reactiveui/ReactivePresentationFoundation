// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the TextBoxBase and TextBox public surface added for WPF parity.</summary>
[NotInParallel]
public sealed class TextBoxParityTests
{
    /// <summary>The arranged size of the scroll fixture.</summary>
    private const double RenderSize = 100;

    /// <summary>The number of lines in the line fixture.</summary>
    private const int WrappedLines = 2;

    /// <summary>The expected length of a line break-terminated first line.</summary>
    private const int FirstLineLength = 3;

    /// <summary>The expected index of the second line.</summary>
    private const int SecondLine = 1;

    /// <summary>An index inside the second line of the fixture.</summary>
    private const int InsideSecondLine = 4;

    /// <summary>A line index beyond the fixture.</summary>
    private const int MissingLine = 5;

    /// <summary>The selection opacity default.</summary>
    private const double DefaultSelectionOpacity = 0.4;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A change block groups several edits into one undo unit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangeBlockGroupsUndo()
    {
        var box = new TextBox { Text = "a" };
        box.BeginChange();
        box.AppendText("b");
        box.AppendText("c");
        box.EndChange();

        await Assert.That(box.CanUndo).IsTrue();
        await Assert.That(box.Undo()).IsTrue();
        await Assert.That(box.Text).IsEqualTo("a");
        await Assert.That(box.CanRedo).IsTrue();
        await Assert.That(box.Redo()).IsTrue();
        await Assert.That(box.Text).IsEqualTo("abc");
    }

    /// <summary>Disabling undo records nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledUndoRecordsNothing()
    {
        var box = new TextBox { Text = "a", IsUndoEnabled = false };
        box.AppendText("b");

        await Assert.That(box.CanUndo).IsFalse();
        await Assert.That(box.Undo()).IsFalse();
    }

    /// <summary>Ending a change that was never begun is invalid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnbalancedEndChangeThrows()
    {
        var box = new TextBox();

        await Assert.That(() => box.EndChange()).Throws<InvalidOperationException>();
    }

    /// <summary>Line queries report breaks and indexes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LineQueriesDescribeText()
    {
        var box = new TextBox { Text = "ab\ncd", AcceptsReturn = true };

        await Assert.That(box.LineCount).IsEqualTo(WrappedLines);
        await Assert.That(box.GetLineLength(0)).IsEqualTo(FirstLineLength);
        await Assert.That(box.GetLineText(0)).IsEqualTo("ab\n");
        await Assert.That(box.GetLineIndexFromCharacterIndex(InsideSecondLine)).IsEqualTo(SecondLine);
        await Assert.That(box.GetCharacterIndexFromLineIndex(SecondLine)).IsEqualTo(FirstLineLength);
        await Assert.That(() => box.GetLineText(MissingLine)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Line limits reject values below one and defaults match WPF.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LineLimitsAreValidated()
    {
        var box = new TextBox();

        await Assert.That(box.MinLines).IsEqualTo(1);
        await Assert.That(box.MaxLines).IsEqualTo(int.MaxValue);
        await Assert.That(box.SelectionOpacity).IsEqualTo(DefaultSelectionOpacity);
        await Assert.That(() => box.MinLines = 0).Throws<ArgumentException>();
        await Assert.That(() => box.MaxLines = 0).Throws<ArgumentException>();
    }

    /// <summary>Scrolling is limited to the available extent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollingIsClamped()
    {
        var box = new TextBox { Text = "x" };
        box.Measure(new(RenderSize, RenderSize));
        box.Arrange(new(0, 0, RenderSize, RenderSize));
        box.ScrollToVerticalOffset(MissingLine);
        box.ScrollToEnd();

        await Assert.That(box.VerticalOffset).IsEqualTo(0);
        await Assert.That(box.HorizontalOffset).IsEqualTo(0);
        await Assert.That(() => box.ScrollToHorizontalOffset(double.NaN)).Throws<ArgumentOutOfRangeException>();
    }
}
