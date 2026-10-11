// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks hosted range Changed events, observer identity, exceptions, and reentry against native WPF.</summary>
[NotInParallel]
public sealed class TextBlockHostRangeChangedParityTests
{
    /// <summary>The edited range notification source.</summary>
    private const string RangeSource = "range";

    /// <summary>The independent range notification source.</summary>
    private const string OtherSource = "other";

    /// <summary>The original run property source.</summary>
    private const string RunSource = "run";

    /// <summary>The host text property source.</summary>
    private const string HostSource = "host";

    /// <summary>The frozen native delete callback trace.</summary>
    private const string DeletionTrace = """
        before: run=abcde block= range=bc offsets=2/4 other=abcde
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        range: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        returned
        after: run=ade block= range= offsets=2/2 other=ade
        """;

    /// <summary>The frozen native empty callback trace.</summary>
    private const string EmptyTrace = """
        before: run=abcde block= range= offsets=2/2 other=abcde
        returned
        after: run=abcde block= range= offsets=2/2 other=abcde
        """;

    /// <summary>The frozen native insert callback trace.</summary>
    private const string InsertionTrace = """
        before: run=abcde block= range= offsets=2/2 other=abcde
        run: run=aXYZbcde block= range= offsets=2/2 other=aXYZbcde sender=True args=True
        range: run=aXYZbcde block= range=XYZ offsets=2/5 other=aXYZbcde sender=True args=True
        returned
        after: run=aXYZbcde block= range=XYZ offsets=2/5 other=aXYZbcde
        """;

    /// <summary>The frozen native range-reenter callback trace.</summary>
    private const string RangeReentryTrace = """
        before: run=abcde block= range=bc offsets=2/4 other=abcde
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        run: run=aXYZde block= range= offsets=2/2 other=aXYZde sender=True args=True
        range: run=aXYZde block= range=XYZ offsets=2/5 other=aXYZde sender=True args=True
        reenter-start
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        run: run=aQde block= range= offsets=2/2 other=aQde sender=True args=True
        range: run=aQde block= range=Q offsets=2/3 other=aQde sender=True args=True
        reenter-end: run=aQde block= range=Q offsets=2/3 other=aQde
        returned
        after: run=aQde block= range=Q offsets=2/3 other=aQde
        """;

    /// <summary>The frozen native range-throw callback trace.</summary>
    private const string RangeThrowTrace = """
        before: run=abcde block= range=bc offsets=2/4 other=abcde
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        run: run=aXYZde block= range= offsets=2/2 other=aXYZde sender=True args=True
        range: run=aXYZde block= range=XYZ offsets=2/5 other=aXYZde sender=True args=True
        caught=InvalidOperationException same=True
        after: run=aXYZde block= range=XYZ offsets=2/5 other=aXYZde
        """;

    /// <summary>The frozen native replace callback trace.</summary>
    private const string ReplacementTrace = """
        before: run=abcde block= range=bc offsets=2/4 other=abcde
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        run: run=aXYZde block= range= offsets=2/2 other=aXYZde sender=True args=True
        range: run=aXYZde block= range=XYZ offsets=2/5 other=aXYZde sender=True args=True
        returned
        after: run=aXYZde block= range=XYZ offsets=2/5 other=aXYZde
        """;

    /// <summary>The frozen native run-reenter callback trace.</summary>
    private const string RunReentryTrace = """
        before: run=abcde block= range=bc offsets=2/4 other=abcde
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        reenter-start
        reenter-end: run=ade block= range=Q offsets=2/3 other=aQde
        run: run=aXYZQde block= range= offsets=2/2 other=aXYZQde sender=True args=True
        range: run=aXYZQde block= range=XYZ offsets=2/5 other=aXYZQde sender=True args=True
        returned
        after: run=aXYZQde block= range=XYZ offsets=2/5 other=aXYZQde
        """;

    /// <summary>The frozen native run-throw callback trace.</summary>
    private const string RunThrowTrace = """
        before: run=abcde block= range=bc offsets=2/4 other=abcde
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        caught=InvalidOperationException same=True
        after: run=ade block= range= offsets=2/2 other=ade
        """;

    /// <summary>The frozen native same callback trace.</summary>
    private const string SameValueTrace = """
        before: run=abcde block= range=bc offsets=2/4 other=abcde
        run: run=ade block= range= offsets=2/2 other=ade sender=True args=True
        run: run=abcde block= range= offsets=2/2 other=abcde sender=True args=True
        range: run=abcde block= range=bc offsets=2/4 other=abcde sender=True args=True
        returned
        after: run=abcde block= range=bc offsets=2/4 other=abcde
        """;

    /// <summary>Checks each native callback transcript and final live range projection.</summary>
    /// <param name="mode">The replacement, callback failure, or nested mutation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("replace")]
    [Arguments("same")]
    [Arguments("delete")]
    [Arguments("insert")]
    [Arguments("empty")]
    [Arguments("range-throw")]
    [Arguments("run-throw")]
    [Arguments("host-throw")]
    [Arguments("range-reenter")]
    [Arguments("run-reenter")]
    public async Task RangeChangedMatchesNativePublication(string mode)
    {
        var actual = await OnSta(() => Capture(mode));
        await Assert.That(actual).IsEqualTo(Expected(mode));
    }

    /// <summary>Captures unmeasured native host property and range notifications.</summary>
    /// <param name="mode">The callback scenario.</param>
    /// <returns>The complete ordered trace.</returns>
    private static string Capture(string mode)
    {
        const int Lower = 1;
        const int SelectionEnd = 3;
        var block = new TextBlock();
        var run = new Run("abcde");
        block.Inlines.Add(run);
        var start = run.ContentStart.GetPositionAtOffset(Lower)!;
        int upper = mode is "insert" or "empty" ? Lower : SelectionEnd;
        var range = new TextRange(start, run.ContentStart.GetPositionAtOffset(upper)!);
        var other = new TextRange(run.ContentStart, run.ContentEnd);
        List<string> log = [];
        string Snapshot() => CaptureSnapshot(block, run, range, other);
        var observer = CreateObserver(mode, log, Snapshot, range, other, run, block);
        EventHandler rangeChanged = (sender, args) => observer.Callback(RangeSource, sender, args);
        EventHandler otherChanged = (sender, args) => observer.Callback(OtherSource, sender, args);
        EventHandler runChanged = (sender, args) => observer.Callback(RunSource, sender, args);
        EventHandler hostChanged = (sender, args) => observer.Callback(HostSource, sender, args);
        var runDescriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        var hostDescriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        range.Changed += rangeChanged;
        other.Changed += otherChanged;
        runDescriptor.AddValueChanged(run, runChanged);
        hostDescriptor.AddValueChanged(block, hostChanged);
        try
        {
            log.Add($"before: {Snapshot()}");
            try
            {
                range.Text = Replacement(mode);
                log.Add("returned");
            }
            catch (Exception error)
            {
                log.Add($"caught={error.GetType().Name} same={ReferenceEquals(error, observer.Failure)}");
            }

            log.Add($"after: {Snapshot()}");
            return $"{string.Join('\n', log)}\n";
        }
        finally
        {
            range.Changed -= rangeChanged;
            other.Changed -= otherChanged;
            runDescriptor.RemoveValueChanged(run, runChanged);
            hostDescriptor.RemoveValueChanged(block, hostChanged);
        }
    }

    /// <summary>Creates the exact native event identity and one-time callback mutation observer.</summary>
    /// <param name="mode">The callback scenario.</param>
    /// <param name="log">The ordered callback trace.</param>
    /// <param name="snapshot">The live state reader.</param>
    /// <param name="range">The edited range.</param>
    /// <param name="other">The independent range.</param>
    /// <param name="run">The original run.</param>
    /// <param name="block">The inline host.</param>
    /// <returns>The shared observer and exact callback exception.</returns>
    private static (Action<string, object?, EventArgs> Callback, Exception Failure) CreateObserver(
        string mode,
        List<string> log,
        Func<string> snapshot,
        TextRange range,
        TextRange other,
        Run run,
        TextBlock block)
    {
        bool acted = false;
        var failure = new InvalidOperationException("failure");
        void Callback(string source, object? sender, EventArgs args)
        {
            object expectedSender = source switch
            {
                RangeSource => range,
                OtherSource => other,
                RunSource => run,
                _ => block,
            };
            log.Add($"{source}: {snapshot()} sender={ReferenceEquals(sender, expectedSender)} args={ReferenceEquals(args, EventArgs.Empty)}");
            if (acted)
            {
                return;
            }

            if (string.Equals(mode, $"{source}-throw", StringComparison.Ordinal))
            {
                acted = true;
                throw failure;
            }

            if (!string.Equals(mode, $"{source}-reenter", StringComparison.Ordinal))
            {
                return;
            }

            acted = true;
            log.Add("reenter-start");
            range.Text = "Q";
            log.Add($"reenter-end: {snapshot()}");
        }

        return (Callback, failure);
    }

    /// <summary>Captures the physical text, cached host property, edited range, and independent range.</summary>
    /// <param name="block">The inline host.</param>
    /// <param name="run">The original run.</param>
    /// <param name="range">The edited range.</param>
    /// <param name="other">The independent range.</param>
    /// <returns>The exact native state projection.</returns>
    private static string CaptureSnapshot(TextBlock block, Run run, TextRange range, TextRange other) =>
        $"run={run.Text} block={block.Text} range={range.Text} " +
        $"offsets={block.ContentStart.GetOffsetToPosition(range.Start)}/{block.ContentStart.GetOffsetToPosition(range.End)} other={other.Text}";

    /// <summary>Gets the native replacement text for each operation.</summary>
    /// <param name="mode">The callback scenario.</param>
    /// <returns>The replacement text.</returns>
    private static string Replacement(string mode) => mode switch
    {
        "same" => "bc",
        "delete" or "empty" => string.Empty,
        _ => "XYZ",
    };

    /// <summary>Gets the frozen native transcript with portable line endings.</summary>
    /// <param name="mode">The native scenario.</param>
    /// <returns>The exact native callback and final-state transcript.</returns>
    private static string Expected(string mode)
    {
        string trace = mode switch
        {
            "replace" or "host-throw" => ReplacementTrace,
            "same" => SameValueTrace,
            "delete" => DeletionTrace,
            "insert" => InsertionTrace,
            "empty" => EmptyTrace,
            "range-throw" => RangeThrowTrace,
            "run-throw" => RunThrowTrace,
            "range-reenter" => RangeReentryTrace,
            "run-reenter" => RunReentryTrace,
            _ => throw new ArgumentException("Unknown callback scenario.", nameof(mode)),
        };
        return $"{trace.ReplaceLineEndings("\n")}\n";
    }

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
}
