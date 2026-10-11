// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordinary local, current and clear operations against native Run mutation boundaries.</summary>
public sealed class TextBlockPhysicalRunOrdinaryTests
{
    /// <summary>Distinguishes raw local replacement publications from accepted current and source retirement.</summary>
    /// <param name="populated">Whether physical characters precede the operation.</param>
    /// <param name="operation">The ordinary assignment route.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task OrdinaryOperationsPublishActualPhysicalBoundaries(
        [Matrix(false, true)] bool populated,
        [Matrix(0, 1, 2, 3, 4)] int operation)
    {
        const int clearOperation = 3;
        var initial = populated ? "abcd" : string.Empty;
        var run = new ObservedRun(initial);
        var document = new FlowDocument(new Paragraph(run));
        List<string> changes = [];
        ObservedRun.Callback.Value = args => changes.Add($"{args.OldValue}>{args.NewValue}");
        Action[] edits =
        [
            () => run.Text = string.Empty,
            () => run.Text = initial,
            () => run.Text = "XYZ",
            () => run.ClearValue(Run.TextProperty),
            () => run.SetCurrentValue(Run.TextProperty, "XYZ"),
        ];
        try
        {
            edits[operation]();
        }
        finally
        {
            ObservedRun.Callback.Value = null;
        }

        string[] expected = populated
            ? [">|>", "abcd>|abcd>abcd|abcd>abcd", "XYZ>|XYZ>XYZ|XYZ>XYZ", ">", "XYZ>XYZ"]
            : [string.Empty, string.Empty, "XYZ>XYZ|>XYZ", string.Empty, ">XYZ"];
        string[] values = [string.Empty, initial, "XYZ", string.Empty, "XYZ"];
        var local = operation == clearOperation ? DependencyProperty.UnsetValue : values[operation];
        await Assert.That(string.Join("|", changes)).IsEqualTo(expected[operation]);
        await Assert.That(run.ReadLocalValue(Run.TextProperty)).IsEqualTo(local);
        await Assert.That(run.Text).IsEqualTo(values[operation]);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo($"{values[operation]}\r\n");
    }

    /// <summary>Observes actual metadata publications during ordinary Run edits.</summary>
    /// <param name="text">The initial physical text.</param>
    public sealed class ObservedRun(string text) : Run(text)
    {
        /// <summary>Retains the callback in the current test context.</summary>
        internal static readonly AsyncLocal<Action<DependencyPropertyChangedEventArgs>?> Callback = new();

        /// <summary>Registers actual derived metadata.</summary>
        static ObservedRun() => TextProperty.OverrideMetadata(typeof(ObservedRun), new FrameworkPropertyMetadata(
            string.Empty,
            static (_, args) => Callback.Value?.Invoke(args)));
    }
}
