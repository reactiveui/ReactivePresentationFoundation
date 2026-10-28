// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native rich text selection normalization before replacement.</summary>
[NotInParallel]
public sealed class RichTextBoxSelectionNativeParityTests
{
    /// <summary>A raw low-surrogate selection collapses after the character before replacement.</summary>
    /// <param name="direction">The raw pointer gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(LogicalDirection.Backward)]
    [Arguments(LogicalDirection.Forward)]
    public async Task SurrogateInteriorSelectionCollapsesBeforeReplacement(LogicalDirection direction)
    {
        var result = await OnSta(() => CaptureReplacement(direction));
        await Assert.That(result.Selected).IsEqualTo(string.Empty);
        await Assert.That(result.Empty).IsTrue();
        await Assert.That(result.Start).IsEqualTo("a\U0001F600".Length);
        await Assert.That(result.End).IsEqualTo("a\U0001F600".Length);
        await Assert.That(result.Text).IsEqualTo("a\U0001F600xb\r\n");
    }

    /// <summary>Captures public selection and replacement using raw run positions.</summary>
    /// <param name="direction">The raw pointer gravity.</param>
    /// <returns>The normalized selection and resulting document text.</returns>
    private static (string Selected, bool Empty, int Start, int End, string Text) CaptureReplacement(LogicalDirection direction)
    {
        var run = new Run("a\U0001F600b");
        var document = new FlowDocument(new Paragraph(run));
        var box = new RichTextBox { Document = document };
        var lowSurrogate = run.ContentStart.GetPositionAtOffset("a\ud83d".Length, direction)!;
        var characterEnd = run.ContentStart.GetPositionAtOffset("a\U0001F600".Length, direction)!;
        box.Selection.Select(lowSurrogate, characterEnd);
        string selected = box.Selection.Text;
        bool empty = box.Selection.IsEmpty;
        int start = run.ContentStart.GetOffsetToPosition(box.Selection.Start);
        int end = run.ContentStart.GetOffsetToPosition(box.Selection.End);
        box.Selection.Text = "x";
        return (selected, empty, start, end, new TextRange(document.ContentStart, document.ContentEnd).Text);
    }

    /// <summary>Runs document operations on an STA thread when available.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The operation result.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
