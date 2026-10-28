// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks empty hosted range replacement against native WPF observations.</summary>
[NotInParallel]
public sealed class TextBlockHostedRangeEmptyTests
{
    /// <summary>Retains literal text and native endpoint gravity when creating the first run.</summary>
    /// <param name="value">The literal replacement text.</param>
    /// <param name="backward">Whether the saved endpoint has backward gravity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", false)]
    [Arguments("", true)]
    [Arguments("Q", false)]
    [Arguments("Q", true)]
    [Arguments("x\ny", false)]
    [Arguments("x\ny", true)]
    [Arguments("x\ry", false)]
    [Arguments("x\r\ny", true)]
    public async Task EmptyReplacementMatchesNative(string value, bool backward)
    {
        var actual = await Capture(() => CaptureCore(value, backward));
        var gravity = backward ? LogicalDirection.Backward : LogicalDirection.Forward;
        await Assert.That(actual).IsEqualTo(Expected(value, gravity));
    }

    /// <summary>Retains native measured publication order and partial state.</summary>
    /// <param name="mode">The host callback mutation.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("normal")]
    [Arguments("throw")]
    [Arguments("reenter")]
    public async Task EmptyReplacementCallbacksMatchNative(string mode)
    {
        var actual = await Capture(() => CaptureCallbacks(mode));
        const string Attached = "block::run=:range=:offset=1;";
        const string Inserted = "block:Q:run=:range=:offset=1;";
        var expected = mode switch
        {
            "throw" => $"{Attached}error;final::run=:range=:offset=1",
            "reenter" => $"{Attached}block:Z:run=:range=:offset=1;{Inserted}changed;final:Q:run=Q:range=Q:offset=1",
            _ => $"{Attached}{Inserted}changed;final:Q:run=Q:range=Q:offset=1",
        };
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Captures native-compatible operations on an STA thread.</summary>
    /// <param name="action">The capture operation.</param>
    /// <returns>The captured native-compatible state.</returns>
    private static Task<string> Capture(Func<string> action)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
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

    /// <summary>Captures physical content and independent live endpoint offsets.</summary>
    /// <param name="value">The literal replacement text.</param>
    /// <param name="backward">Whether the saved endpoint has backward gravity.</param>
    /// <returns>The captured physical content and offsets.</returns>
    private static string CaptureCore(string value, bool backward)
    {
        var host = new TextBlock();
        var gravity = backward ? LogicalDirection.Backward : LogicalDirection.Forward;
        var pointer = host.ContentStart.GetPositionAtOffset(0, gravity)!;
        var range = new TextRange(pointer, pointer);
        var saved = range.Start;
        var changes = 0;
        range.Changed += (_, _) => changes++;
        range.Text = value;
        var runText = host.Inlines.FirstInline is Run run ? run.Text : string.Empty;
        return $"{host.Inlines.Count}|{range.Text}|{changes}|{host.ContentStart.GetOffsetToPosition(range.Start)}|"
            + $"{host.ContentStart.GetOffsetToPosition(range.End)}|{range.Start.LogicalDirection}|{range.End.LogicalDirection}|"
            + $"{saved.LogicalDirection}|{host.ContentStart.GetOffsetToPosition(saved)}|{runText}";
    }

    /// <summary>Returns the captured native WPF state for this bounded cohort.</summary>
    /// <param name="value">The literal replacement text.</param>
    /// <param name="gravity">The initial endpoint gravity.</param>
    /// <returns>The expected physical content and offsets.</returns>
    private static string Expected(string value, LogicalDirection gravity)
    {
        var empty = value.Length == 0;
        const int RunEdges = 2;
        return $"{(empty ? 0 : 1)}|{value}|{(empty ? 0 : 1)}|{(empty ? 0 : 1)}|{(empty ? 0 : value.Length + 1)}|"
            + $"{(empty ? gravity : LogicalDirection.Backward)}|{(empty ? gravity : LogicalDirection.Forward)}|{gravity}|"
            + $"{(empty || gravity == LogicalDirection.Backward ? 0 : value.Length + RunEdges)}|{value}";
    }

    /// <summary>Captures host publication without reentering the active range.</summary>
    /// <param name="mode">The host callback mutation.</param>
    /// <returns>The ordered callback states.</returns>
    private static string CaptureCallbacks(string mode)
    {
#if !RPF_NATIVE_ORACLE
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
#endif
            var host = new TextBlock();
            const int MeasureSize = 500;
            host.Measure(new(MeasureSize, MeasureSize));
            var range = new TextRange(host.ContentStart, host.ContentEnd);
            List<string> output = [];
            var calls = 0;
            void Append(string label)
            {
                output.Add($"{label}:{host.Text}:run={(host.Inlines.FirstInline as Run)?.Text}:range={range.Text}:offset={host.ContentStart.GetOffsetToPosition(range.Start)}");
            }

            var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock))!;
            descriptor.AddValueChanged(host, (_, _) =>
            {
                calls++;
                Append("block");
                output.Add(";");
                if (calls != 1)
                {
                    return;
                }

                if (mode == "throw")
                {
                    throw new InvalidOperationException("Observed callback failure.");
                }

                if (mode != "reenter")
                {
                    return;
                }

                host.Text = "Z";
            });
            range.Changed += (_, _) => output.Add("changed;");
            try
            {
                range.Text = "Q";
            }
            catch (InvalidOperationException)
            {
                output.Add("error;");
            }

            Append("final");
            return string.Concat(output);
#if !RPF_NATIVE_ORACLE
        }
        finally
        {
            TextServices.Measurer = previous;
        }
#endif
    }
}
