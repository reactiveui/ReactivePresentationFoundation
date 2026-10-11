// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks empty hosted range replacement against native WPF on .NET 10 and .NET 11.</summary>
[NotInParallel]
public sealed class TextBlockEmptyHostRangeReplacementParityTests
{
    /// <summary>The opening and closing symbols added by an inserted run.</summary>
    private const int RunSymbolExtent = 2;

#if !RPF_NATIVE_ORACLE
    /// <summary>The previously registered text measurer.</summary>
    private ITextMeasurer? _previousMeasurer;
#endif

    /// <summary>Gets the 144 native empty-host, layout, endpoint, and replacement combinations.</summary>
    /// <returns>The native-supported replacement cases.</returns>
    public static IEnumerable<(bool WithSpan, bool Measured, string Mode, string? Value)> Cases()
    {
        foreach (bool withSpan in new[] { false, true })
        {
            foreach (bool measured in new[] { false, true })
            {
                foreach (string mode in new[] { "full", "reverse", "start", "end", "inner-b", "inner-f" })
                {
                    foreach (string? value in new string?[] { "X", string.Empty, "X\nY", "X\rY", "X\r\nY", null })
                    {
                        yield return (withSpan, measured, mode, value);
                    }
                }
            }
        }
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Installs deterministic measurement for hosted layout.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the original text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>Preserves native empty-host graph, endpoint, anchor, and notification behavior.</summary>
    /// <param name="withSpan">Whether the host contains a retained empty span.</param>
    /// <param name="measured">Whether the host has participated in layout.</param>
    /// <param name="mode">The initial endpoint ordering or collapsed boundary.</param>
    /// <param name="value">The replacement text, including null rejection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task EmptyHostReplacementMatchesNativeState(bool withSpan, bool measured, string mode, string? value)
    {
        var actual = await OnSta(() => CaptureReplacement(withSpan, measured, mode, value));
        bool inserted = !string.IsNullOrEmpty(value);
        int baseOffset = withSpan ? 1 : 0;
        int length = value?.Length ?? 0;
        await Assert.That(actual.Initial.Start).IsEqualTo(baseOffset);
        await Assert.That(actual.Initial.End).IsEqualTo(baseOffset);
        await Assert.That(actual.Error is not null).IsEqualTo(value is null);
        if (actual.Error is not null)
        {
            await Assert.That(actual.Error.ParamName).IsEqualTo("textData");
        }

        await VerifyGraph(actual, withSpan, inserted, value);
        await VerifyRange(actual, inserted, baseOffset, value);
        await VerifyAnchors(actual, inserted, baseOffset, length);
        string expectedEvents = string.Empty;
        if (inserted)
        {
            expectedEvents = measured ? $"block::|block::{value}|range:{value}:{value}" : $"range:{value}:";
        }

        await Assert.That(actual.Property).IsEqualTo(measured && inserted ? value : string.Empty);
        await Assert.That(actual.Events).IsEqualTo(expectedEvents);
    }

    /// <summary>Checks physical run insertion and retained span ownership.</summary>
    /// <param name="actual">The captured replacement.</param>
    /// <param name="withSpan">Whether the host initially contained a span.</param>
    /// <param name="inserted">Whether nonempty text was inserted.</param>
    /// <param name="value">The assigned text.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyGraph(ReplacementObservation actual, bool withSpan, bool inserted, string? value)
    {
        await Assert.That(actual.Graph.HostCount).IsEqualTo(withSpan || inserted ? 1 : 0);
        await Assert.That(actual.Graph.SpanRetained).IsTrue();
        await Assert.That(actual.Graph.SpanCount).IsEqualTo(withSpan && inserted ? 1 : 0);
        await Assert.That(actual.Graph.RunPresent).IsEqualTo(inserted);
        await Assert.That(actual.Graph.ParentPreserved).IsTrue();
        await Assert.That(actual.Graph.RunText).IsEqualTo(inserted ? value : null);
    }

    /// <summary>Checks selected text, endpoint identities, and saved endpoint gravity.</summary>
    /// <param name="actual">The captured replacement.</param>
    /// <param name="inserted">Whether nonempty text was inserted.</param>
    /// <param name="baseOffset">The original empty content offset.</param>
    /// <param name="value">The assigned text.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyRange(ReplacementObservation actual, bool inserted, int baseOffset, string? value)
    {
        int length = value?.Length ?? 0;
        await Assert.That(actual.Range.Text).IsEqualTo(value ?? string.Empty);
        await Assert.That(actual.Range.Start).IsEqualTo(baseOffset + (inserted ? 1 : 0));
        await Assert.That(actual.Range.End).IsEqualTo(baseOffset + (inserted ? length + 1 : 0));
        await Assert.That(actual.Range.StartGravity).IsEqualTo(inserted ? LogicalDirection.Backward : actual.Initial.Gravity);
        await Assert.That(actual.Range.EndGravity).IsEqualTo(inserted ? LogicalDirection.Forward : actual.Initial.Gravity);
        await Assert.That(actual.Saved.StartRetained).IsEqualTo(!inserted);
        await Assert.That(actual.Saved.EndRetained).IsEqualTo(!inserted);
        int savedOffset = baseOffset + (inserted && actual.Initial.Gravity == LogicalDirection.Forward ? length + RunSymbolExtent : 0);
        await Assert.That(actual.Saved.Start).IsEqualTo(savedOffset);
        await Assert.That(actual.Saved.End).IsEqualTo(savedOffset);
    }

    /// <summary>Checks every original host boundary in both logical directions.</summary>
    /// <param name="actual">The captured replacement.</param>
    /// <param name="inserted">Whether nonempty text was inserted.</param>
    /// <param name="baseOffset">The original empty content offset.</param>
    /// <param name="length">The assigned text length.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyAnchors(ReplacementObservation actual, bool inserted, int baseOffset, int length)
    {
        foreach (var anchor in actual.Anchors)
        {
            bool shifts = anchor.Original > baseOffset || (anchor.Original == baseOffset && anchor.Gravity == LogicalDirection.Forward);
            int expected = anchor.Original + (inserted && shifts ? length + RunSymbolExtent : 0);
            await Assert.That(anchor.Offset).IsEqualTo(expected);
        }
    }

    /// <summary>Captures all live document state on its owning thread.</summary>
    /// <param name="withSpan">Whether an empty span is present.</param>
    /// <param name="measured">Whether to lay out the empty host.</param>
    /// <param name="mode">The initial range endpoints.</param>
    /// <param name="value">The assigned text.</param>
    /// <returns>The complete replacement observation.</returns>
    private static ReplacementObservation CaptureReplacement(bool withSpan, bool measured, string mode, string? value)
    {
        var block = new TextBlock();
        Span? span = withSpan ? new Span() : null;
        if (span is not null)
        {
            block.Inlines.Add(span);
        }

        MeasureHost(block, measured);
        var root = block.ContentStart;
        int extent = root.GetOffsetToPosition(block.ContentEnd);
        var pointers = CapturePointers(root, extent);
        var range = CreateRange(block, span, mode);
        var oldStart = range.Start;
        var oldEnd = range.End;
        var initial = (Start: root.GetOffsetToPosition(oldStart), End: root.GetOffsetToPosition(oldEnd), Gravity: oldStart.LogicalDirection);
        List<string> events = [];
        EventHandler rangeChanged = (_, _) => events.Add($"range:{range.Text}:{block.Text}");
        EventHandler hostChanged = (_, _) => events.Add($"block:{range.Text}:{block.Text}");
        var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        range.Changed += rangeChanged;
        descriptor.AddValueChanged(block, hostChanged);
        try
        {
            ArgumentNullException? error = null;
            try
            {
                range.Text = value!;
            }
            catch (ArgumentNullException exception)
            {
                error = exception;
            }

            return new(
                initial,
                CaptureGraph(block, span),
                block.Text,
                (range.Text, root.GetOffsetToPosition(range.Start), root.GetOffsetToPosition(range.End), range.Start.LogicalDirection, range.End.LogicalDirection),
                (ReferenceEquals(oldStart, range.Start), ReferenceEquals(oldEnd, range.End), root.GetOffsetToPosition(oldStart), root.GetOffsetToPosition(oldEnd)),
                CaptureOffsets(root, pointers),
                string.Join('|', events),
                error);
        }
        finally
        {
            range.Changed -= rangeChanged;
            descriptor.RemoveValueChanged(block, hostChanged);
        }
    }

    /// <summary>Lays out the empty host for the measured native cohort.</summary>
    /// <param name="block">The empty inline host.</param>
    /// <param name="measured">Whether layout is required.</param>
    private static void MeasureHost(TextBlock block, bool measured)
    {
        if (!measured)
        {
            return;
        }

        const int LayoutExtent = 300;
        block.Measure(new(LayoutExtent, LayoutExtent));
        block.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
    }

    /// <summary>Captures every original symbol boundary in both logical directions.</summary>
    /// <param name="root">The host content origin.</param>
    /// <param name="extent">The original symbol extent.</param>
    /// <returns>The retained live pointers.</returns>
    private static List<(int Original, LogicalDirection Gravity, TextPointer Pointer)> CapturePointers(TextPointer root, int extent)
    {
        List<(int Original, LogicalDirection Gravity, TextPointer Pointer)> pointers = [];
        for (int offset = 0; offset <= extent; offset++)
        {
            pointers.Add((offset, LogicalDirection.Backward, root.GetPositionAtOffset(offset, LogicalDirection.Backward)!));
            pointers.Add((offset, LogicalDirection.Forward, root.GetPositionAtOffset(offset, LogicalDirection.Forward)!));
        }

        return pointers;
    }

    /// <summary>Reads final offsets from each saved live pointer.</summary>
    /// <param name="root">The host content origin.</param>
    /// <param name="pointers">The retained host boundaries.</param>
    /// <returns>The immutable anchor observations.</returns>
    private static (int Original, LogicalDirection Gravity, int Offset)[] CaptureOffsets(
        TextPointer root,
        List<(int Original, LogicalDirection Gravity, TextPointer Pointer)> pointers)
    {
        List<(int Original, LogicalDirection Gravity, int Offset)> offsets = [];
        foreach (var anchor in pointers)
        {
            offsets.Add((anchor.Original, anchor.Gravity, root.GetOffsetToPosition(anchor.Pointer)));
        }

        return offsets.ToArray();
    }

    /// <summary>Reads physical graph ownership and inserted literal text.</summary>
    /// <param name="block">The inline host.</param>
    /// <param name="span">The optional original empty span.</param>
    /// <returns>The immutable inline graph observation.</returns>
    private static (int HostCount, bool SpanRetained, int SpanCount, bool RunPresent, bool ParentPreserved, string? RunText) CaptureGraph(TextBlock block, Span? span)
    {
        var run = (span?.Inlines.FirstInline ?? block.Inlines.FirstInline) as Run;
        return (block.Inlines.Count, span is null || ReferenceEquals(block.Inlines.FirstInline, span), span?.Inlines.Count ?? 0,
            run is not null, run is null || ReferenceEquals(run.Parent, (object?)span ?? block), run?.Text);
    }

    /// <summary>Creates a range from each native empty-host endpoint shape.</summary>
    /// <param name="block">The inline host.</param>
    /// <param name="span">The optional retained empty span.</param>
    /// <param name="mode">The endpoint ordering or collapsed boundary.</param>
    /// <returns>The initial range.</returns>
    private static TextRange CreateRange(TextBlock block, Span? span, string mode)
    {
        var inner = span?.ContentStart ?? block.ContentStart;
        var (start, end) = mode switch
        {
            "full" => (block.ContentStart, block.ContentEnd),
            "reverse" => (block.ContentEnd, block.ContentStart),
            "start" => (block.ContentStart, block.ContentStart),
            "end" => (block.ContentEnd, block.ContentEnd),
            "inner-b" => Collapsed(inner.GetPositionAtOffset(0, LogicalDirection.Backward)!),
            "inner-f" => Collapsed(inner.GetPositionAtOffset(0, LogicalDirection.Forward)!),
            _ => throw new ArgumentException("Unknown endpoint scenario.", nameof(mode)),
        };
        return new(start, end);
    }

    /// <summary>Uses the same pointer for both collapsed range endpoints.</summary>
    /// <param name="pointer">The selected endpoint.</param>
    /// <returns>The collapsed endpoint pair.</returns>
    private static (TextPointer Start, TextPointer End) Collapsed(TextPointer pointer) => (pointer, pointer);

    /// <summary>Runs document operations on a fresh STA thread where supported.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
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

    /// <summary>The replacement state captured on the owning document thread.</summary>
    /// <param name="Initial">The initial range offsets and collapsed gravity.</param>
    /// <param name="Graph">The host, retained span, and inserted run state.</param>
    /// <param name="Property">The cached host text property after replacement.</param>
    /// <param name="Range">The resulting text, symbol offsets, and endpoint gravities.</param>
    /// <param name="Saved">The original endpoint identities and resulting offsets.</param>
    /// <param name="Anchors">Every original host boundary in both gravities.</param>
    /// <param name="Events">The complete ordered range and host notification trace.</param>
    /// <param name="Error">The null rejection, if any.</param>
    private sealed record ReplacementObservation(
        (int Start, int End, LogicalDirection Gravity) Initial,
        (int HostCount, bool SpanRetained, int SpanCount, bool RunPresent, bool ParentPreserved, string? RunText) Graph,
        string Property,
        (string Text, int Start, int End, LogicalDirection StartGravity, LogicalDirection EndGravity) Range,
        (bool StartRetained, bool EndRetained, int Start, int End) Saved,
        (int Original, LogicalDirection Gravity, int Offset)[] Anchors,
        string Events,
        ArgumentNullException? Error);
}
