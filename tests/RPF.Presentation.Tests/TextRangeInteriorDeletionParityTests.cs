// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks strictly interior direct-run deletion against native WPF on .NET 10 and .NET 11.</summary>
[NotInParallel]
public sealed class TextRangeInteriorDeletionParityTests
{
    /// <summary>Checks identity, formatting, anchors and notification for each input gravity pair.</summary>
    /// <param name="lower">The original lower pointer gravity.</param>
    /// <param name="upper">The original upper pointer gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(LogicalDirection.Backward, LogicalDirection.Backward)]
    [Arguments(LogicalDirection.Backward, LogicalDirection.Forward)]
    [Arguments(LogicalDirection.Forward, LogicalDirection.Backward)]
    [Arguments(LogicalDirection.Forward, LogicalDirection.Forward)]
    public async Task EmptyReplacementPreservesNativeDirectRunState(LogicalDirection lower, LogicalDirection upper)
    {
        var actual = await OnSta(() => DeleteInterior(lower, upper));
        await Assert.That(actual.Text).IsEqualTo("123|abef|XYZ");
        await Assert.That(actual.Owners).IsEqualTo("True|True|True|True|True|True|True|True|True");
        await Assert.That(actual.Formatting).IsEqualTo("True|True|True|True|True|True|True|True|True|True|True|True");
        await Assert.That(actual.Range).IsEqualTo("8/Backward/Run/Text/Text|8/Backward/Run/Text/Text|True|True|0|");
        const string FixedAnchors = "8/Backward/Run/Text/Text|8/Forward/Run/Text/Text|8/Backward/Run/Text/Text|8/Forward/Run/Text/Text";
        var expectedAnchors = $"8/{lower}/Run/Text/Text|8/{upper}/Run/Text/Text|{FixedAnchors}";
        await Assert.That(actual.Anchors).IsEqualTo(expectedAnchors);
        await Assert.That(actual.Changes).IsEqualTo(1);
    }

    /// <summary>Captures the observable state before leaving the document's STA thread.</summary>
    /// <param name="lower">The lower pointer gravity.</param>
    /// <param name="upper">The upper pointer gravity.</param>
    /// <returns>The native-comparable state.</returns>
    private static DeletionState DeleteInterior(LogicalDirection lower, LogicalDirection upper)
    {
        const int DeletionStart = 2;
        const int DeletionEnd = 4;
        var paragraph = new Paragraph { Foreground = Brushes.Blue, FontWeight = FontWeights.SemiBold };
        var before = new Run("123") { Foreground = Brushes.Aqua };
        var target = new Run("abcdef") { Foreground = Brushes.Red };
        var after = new Run("XYZ") { FontWeight = FontWeights.Black };
        paragraph.Inlines.Add(before);
        paragraph.Inlines.Add(target);
        paragraph.Inlines.Add(after);
        var document = new FlowDocument(paragraph);
        var start = target.ContentStart.GetPositionAtOffset(DeletionStart, lower)!;
        var end = target.ContentStart.GetPositionAtOffset(DeletionEnd, upper)!;
        var anchors = new[]
        {
            start, end,
            start.GetPositionAtOffset(0, LogicalDirection.Backward)!,
            start.GetPositionAtOffset(0, LogicalDirection.Forward)!,
            end.GetPositionAtOffset(0, LogicalDirection.Backward)!,
            end.GetPositionAtOffset(0, LogicalDirection.Forward)!,
        };
        var range = new TextRange(start, end);
        int changes = 0;
        range.Changed += (_, _) => changes++;
        range.Text = string.Empty;
        return new(
            string.Join('|', before.Text, target.Text, after.Text),
            string.Join(
                '|',
                ReferenceEquals(document.Blocks.FirstBlock, paragraph),
                ReferenceEquals(paragraph.Parent, document),
                ReferenceEquals(paragraph.Inlines.FirstInline, before),
                ReferenceEquals(before.NextInline, target),
                ReferenceEquals(target.NextInline, after),
                ReferenceEquals(paragraph.Inlines.LastInline, after),
                ReferenceEquals(before.Parent, paragraph),
                ReferenceEquals(target.Parent, paragraph),
                ReferenceEquals(after.Parent, paragraph)),
            string.Join(
                '|',
                ReferenceEquals(before.Foreground, Brushes.Aqua),
                ReferenceEquals(before.ReadLocalValue(TextElement.ForegroundProperty), Brushes.Aqua),
                before.FontWeight == FontWeights.SemiBold,
                ReferenceEquals(before.ReadLocalValue(TextElement.FontWeightProperty), DependencyProperty.UnsetValue),
                ReferenceEquals(target.Foreground, Brushes.Red),
                ReferenceEquals(target.ReadLocalValue(TextElement.ForegroundProperty), Brushes.Red),
                target.FontWeight == FontWeights.SemiBold,
                ReferenceEquals(target.ReadLocalValue(TextElement.FontWeightProperty), DependencyProperty.UnsetValue),
                ReferenceEquals(after.Foreground, Brushes.Blue),
                ReferenceEquals(after.ReadLocalValue(TextElement.ForegroundProperty), DependencyProperty.UnsetValue),
                after.FontWeight == FontWeights.Black,
                Equals(after.ReadLocalValue(TextElement.FontWeightProperty), FontWeights.Black)),
            string.Join('|', Position(paragraph, range.Start), Position(paragraph, range.End), range.IsEmpty, ReferenceEquals(range.Start, range.End), range.Start.CompareTo(range.End), range.Text),
            CaptureAnchors(paragraph, anchors),
            changes);
    }

    /// <summary>Captures each independent pointer without moving it.</summary>
    /// <param name="paragraph">The offset origin.</param>
    /// <param name="anchors">The independent pointers.</param>
    /// <returns>The native-comparable anchor state.</returns>
    private static string CaptureAnchors(Paragraph paragraph, TextPointer[] anchors)
    {
        var states = new string[anchors.Length];
        for (int index = 0; index < anchors.Length; index++)
        {
            states[index] = Position(paragraph, anchors[index]);
        }

        return string.Join('|', states);
    }

    /// <summary>Captures a pointer's offset, gravity, owner and adjacent contexts.</summary>
    /// <param name="paragraph">The offset origin.</param>
    /// <param name="pointer">The pointer to capture.</param>
    /// <returns>The native-comparable pointer state.</returns>
    private static string Position(Paragraph paragraph, TextPointer pointer) =>
        $"{paragraph.ContentStart.GetOffsetToPosition(pointer)}/{pointer.LogicalDirection}/{pointer.Parent?.GetType().Name}/" +
        $"{pointer.GetPointerContext(LogicalDirection.Backward)}/{pointer.GetPointerContext(LogicalDirection.Forward)}";

    /// <summary>Runs the document mutation on an STA thread when available.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The document operation.</param>
    /// <returns>The captured state.</returns>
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

    /// <summary>The state captured after the deletion.</summary>
    /// <param name="Text">The surviving sibling and target text.</param>
    /// <param name="Owners">The original element and owner identities.</param>
    /// <param name="Formatting">The local and inherited formatting checks.</param>
    /// <param name="Range">The collapsed range state.</param>
    /// <param name="Anchors">The independent pointer states.</param>
    /// <param name="Changes">The range notification count.</param>
    private sealed record DeletionState(string Text, string Owners, string Formatting, string Range, string Anchors, int Changes);
}
