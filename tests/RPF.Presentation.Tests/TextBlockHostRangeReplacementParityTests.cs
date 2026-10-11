// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks same-run hosted range replacement against native WPF on .NET 10 and .NET 11.</summary>
[NotInParallel]
public sealed class TextBlockHostRangeReplacementParityTests
{
    /// <summary>The original text shared by the native replacement cohort.</summary>
    private const string OriginalText = "abcd";

    /// <summary>The text assigned by a nested callback edit.</summary>
    private const string NestedText = "INNER";

    /// <summary>The error for an unsupported callback scenario.</summary>
    private const string UnknownCallback = "Unknown callback scenario.";

#if !RPF_NATIVE_ORACLE
    /// <summary>The previously registered text measurer.</summary>
    private ITextMeasurer? _previousMeasurer;
#endif

    /// <summary>Gets all 240 native same-run endpoint, gravity, value, order, and layout combinations.</summary>
    /// <returns>The native-supported hosted range cases.</returns>
    public static IEnumerable<(int Lower, int Upper, LogicalDirection Gravity, string? Value, bool Reverse, bool Measured)> Cases()
    {
        const int InteriorEnd = 3;
        foreach (var (lower, upper) in new[] { (0, 0), (1, 1), (OriginalText.Length, OriginalText.Length), (0, OriginalText.Length), (1, InteriorEnd) })
        {
            foreach (var gravity in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
            {
                foreach (var value in new string?[] { string.Empty, "X", "X\nY", "X\rY", "X\r\nY", null })
                {
                    foreach (bool reverse in new[] { false, true })
                    {
                        foreach (bool measured in new[] { false, true })
                        {
                            yield return (lower, upper, gravity, value, reverse, measured);
                        }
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

    /// <summary>Preserves native literal text, physical identity, range endpoints, and live anchors.</summary>
    /// <param name="lower">The lower run-relative endpoint.</param>
    /// <param name="upper">The upper run-relative endpoint.</param>
    /// <param name="gravity">The input endpoint gravity.</param>
    /// <param name="value">The replacement text, including null rejection.</param>
    /// <param name="reverse">Whether to reverse the range constructor arguments.</param>
    /// <param name="measured">Whether the host has participated in layout.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task SameRunReplacementMatchesNativeState(int lower, int upper, LogicalDirection gravity, string? value, bool reverse, bool measured)
    {
        var actual = await OnSta(() => CaptureReplacement(lower, upper, gravity, value, reverse, measured));
        await Assert.That(actual.Identity.InitialStable).IsTrue();
        await Assert.That(actual.Run.GraphPreserved).IsTrue();
        await Assert.That(actual.Error is not null).IsEqualTo(value is null);
        if (value is null)
        {
            await Assert.That(actual.Error!.ParamName).IsEqualTo("textData");
            await Assert.That(actual.Run.Text).IsEqualTo(OriginalText);
            await Assert.That(actual.Property.After).IsEqualTo(actual.Property.Before);
            await Assert.That(actual.Range.Text).IsEqualTo(OriginalText[lower..upper]);
            await Assert.That(actual.Range.Start).IsEqualTo(lower + 1);
            await Assert.That(actual.Range.End).IsEqualTo(upper + 1);
            await Assert.That(actual.Identity.StartRetained).IsTrue();
            await Assert.That(actual.Identity.EndRetained).IsTrue();
        }
        else
        {
            await VerifyReplacement(actual, lower, upper, gravity, value, measured);
        }

        foreach (var anchor in actual.Anchors)
        {
            int expected = value is null ? anchor.Original : ReplacementOffset(anchor.Original, anchor.Gravity, lower, upper, value.Length);
            await Assert.That(anchor.Offset).IsEqualTo(expected);
        }

        var initialStartGravity = lower == upper ? gravity : LogicalDirection.Backward;
        var initialEndGravity = lower == upper ? gravity : LogicalDirection.Forward;
        int savedStart = value is null ? lower : ReplacementOffset(lower, initialStartGravity, lower, upper, value.Length);
        int savedEnd = value is null ? upper : ReplacementOffset(upper, initialEndGravity, lower, upper, value.Length);
        await Assert.That(actual.Saved.Start).IsEqualTo(savedStart);
        await Assert.That(actual.Saved.End).IsEqualTo(savedEnd);
        await Assert.That(actual.Saved.StartGravity).IsEqualTo(initialStartGravity);
        await Assert.That(actual.Saved.EndGravity).IsEqualTo(initialEndGravity);
    }

    /// <summary>Publishes native deletion and insertion phases, retaining partial state when callbacks throw.</summary>
    /// <param name="mode">The callback boundary that throws, or the successful path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("normal")]
    [Arguments("run-throw")]
    [Arguments("block-throw")]
    [Arguments("run-throw2")]
    [Arguments("block-throw2")]
    public async Task ReplacementCallbacksMatchNativePhysicalState(string mode)
    {
        var actual = await OnSta(() => CaptureCallbacks(mode));
        await Assert.That(actual).IsEqualTo(ExpectedCallbacks(mode));
    }

    /// <summary>Preserves native nested edits, callback order, final content, and live anchors.</summary>
    /// <param name="mode">The successful native reentrant mutation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("run-run")]
    [Arguments("run-range")]
    [Arguments("block-block")]
    public async Task ReentrantReplacementCallbacksMatchNativePhysicalState(string mode)
    {
        var actual = await OnSta(() => CaptureCallbacks(mode));
        await Assert.That(actual).IsEqualTo(ExpectedReentrantCallbacks(mode));
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Rejects continued insertion after a deletion callback replaces the host's inline tree.</summary>
    /// <remarks>This is an RPF robustness check; native WPF fails fast for this callback mutation.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedRunCallbackRobustnessRejectsContinuedInsertion()
    {
        var actual = await OnSta(static () => CaptureOwnerMutationRobustness(move: false));
        await Assert.That(actual.Error).IsTypeOf<ArgumentException>();
        await Assert.That(actual.Error!.Message).IsEqualTo("TextPointer is not in the TextTree associated with this object.");
        await Assert.That(actual.RunText).IsEqualTo("ade");
        await Assert.That(actual.OriginalText).IsEqualTo(NestedText);
        await Assert.That(actual.DestinationText).IsEqualTo(string.Empty);
        await Assert.That(actual.ExpectedParent).IsTrue();
        await Assert.That(actual.Callbacks).IsEqualTo(1);
    }

    /// <summary>Rejects continued insertion into a run moved to a second host by a deletion callback.</summary>
    /// <remarks>This is an RPF robustness check; native WPF fails fast for this callback mutation.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovedRunCallbackRobustnessRejectsContinuedInsertion()
    {
        var actual = await OnSta(static () => CaptureOwnerMutationRobustness(move: true));
        await Assert.That(actual.Error).IsTypeOf<ArgumentException>();
        await Assert.That(actual.Error!.Message).IsEqualTo("TextPointer is not in the TextTree associated with this object.");
        await Assert.That(actual.RunText).IsEqualTo("ade");
        await Assert.That(actual.OriginalText).IsEqualTo(string.Empty);
        await Assert.That(actual.DestinationText).IsEqualTo("ade");
        await Assert.That(actual.ExpectedParent).IsTrue();
        await Assert.That(actual.Callbacks).IsEqualTo(1);
    }

    /// <summary>Captures safe rejection after a deletion callback changes the original run's owner.</summary>
    /// <param name="move">Whether to move the run instead of replacing its original host's text.</param>
    /// <returns>The failure and the surviving physical content in each host.</returns>
    private static (Exception? Error, string RunText, string OriginalText, string DestinationText, bool ExpectedParent, int Callbacks) CaptureOwnerMutationRobustness(bool move)
    {
        const double LayoutExtent = 500;
        const int Lower = 1;
        const int Upper = 3;
        var run = new Run("abcde");
        var original = new TextBlock(run);
        var destination = new TextBlock();
        original.Measure(new(LayoutExtent, LayoutExtent));
        var range = new TextRange(run.ContentStart.GetPositionAtOffset(Lower)!, run.ContentStart.GetPositionAtOffset(Upper)!);
        int callbacks = 0;
        var descriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        EventHandler changed = (_, _) =>
        {
            callbacks++;
            if (callbacks != 1)
            {
                return;
            }

            if (move)
            {
                _ = original.Inlines.Remove(run);
                destination.Inlines.Add(run);
            }
            else
            {
                original.Text = NestedText;
            }
        };
        descriptor.AddValueChanged(run, changed);
        Exception? failure = null;
        try
        {
            range.Text = "XYZ";
        }
        catch (Exception error)
        {
            failure = error;
        }
        finally
        {
            descriptor.RemoveValueChanged(run, changed);
        }

        return (
            failure,
            run.Text,
            new TextRange(original.ContentStart, original.ContentEnd).Text,
            new TextRange(destination.ContentStart, destination.ContentEnd).Text,
            move ? ReferenceEquals(run.Parent, destination) : run.Parent is null,
            callbacks);
    }
#endif

    /// <summary>Verifies successful replacement and the collapsed empty no-op.</summary>
    /// <param name="actual">The state captured on the owning thread.</param>
    /// <param name="lower">The original lower offset.</param>
    /// <param name="upper">The original upper offset.</param>
    /// <param name="gravity">The original input gravity.</param>
    /// <param name="value">The non-null replacement.</param>
    /// <param name="measured">Whether layout preceded the edit.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyReplacement(ReplacementObservation actual, int lower, int upper, LogicalDirection gravity, string value, bool measured)
    {
        string expected = OriginalText[..lower] + value + OriginalText[upper..];
        bool noOp = lower == upper && value.Length == 0;
        var endGravity = value.Length > 0 ? LogicalDirection.Forward : LogicalDirection.Backward;
        if (noOp)
        {
            endGravity = gravity;
        }

        await Assert.That(actual.Run.Text).IsEqualTo(expected);
        await Assert.That(actual.Range.Text).IsEqualTo(value);
        await Assert.That(actual.Range.Start).IsEqualTo(lower + 1);
        await Assert.That(actual.Range.End).IsEqualTo(lower + value.Length + 1);
        await Assert.That(actual.Range.StartGravity).IsEqualTo(noOp ? gravity : LogicalDirection.Backward);
        await Assert.That(actual.Range.EndGravity).IsEqualTo(endGravity);
        await Assert.That(actual.Property.After).IsEqualTo(measured && !noOp ? expected : actual.Property.Before);
        if (!noOp)
        {
            return;
        }

        await Assert.That(actual.Identity.StartRetained).IsTrue();
        await Assert.That(actual.Identity.EndRetained).IsTrue();
    }

    /// <summary>Captures replacement state without crossing the document thread with live objects.</summary>
    /// <param name="lower">The original lower offset.</param>
    /// <param name="upper">The original upper offset.</param>
    /// <param name="gravity">The original input gravity.</param>
    /// <param name="value">The requested replacement.</param>
    /// <param name="reverse">Whether constructor arguments are reversed.</param>
    /// <param name="measured">Whether to measure and arrange the host.</param>
    /// <returns>The native-comparable result.</returns>
    private static ReplacementObservation CaptureReplacement(int lower, int upper, LogicalDirection gravity, string? value, bool reverse, bool measured)
    {
        const double LayoutExtent = 300;
        var run = new Run(OriginalText);
        var block = new TextBlock(run);
        if (measured)
        {
            block.Measure(new(LayoutExtent, LayoutExtent));
            block.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        }

        var root = block.ContentStart;
        string beforeProperty = block.Text;
        var anchors = CreateAnchors(run);
        var inputStart = run.ContentStart.GetPositionAtOffset(lower, gravity)!;
        var inputEnd = run.ContentStart.GetPositionAtOffset(upper, gravity)!;
        var range = new TextRange(reverse ? inputEnd : inputStart, reverse ? inputStart : inputEnd);
        var oldStart = range.Start;
        var oldEnd = range.End;
        bool initialStable = ReferenceEquals(oldStart, range.Start) && ReferenceEquals(oldEnd, range.End);
        ArgumentNullException? error = null;
        try
        {
            range.Text = value!;
        }
        catch (ArgumentNullException failure)
        {
            error = failure;
        }

        return new(
            (run.Text, block.Inlines.Count == 1 && ReferenceEquals(block.Inlines.FirstInline, run) && ReferenceEquals(block.Inlines.LastInline, run) && ReferenceEquals(run.Parent, block)),
            (beforeProperty, block.Text),
            (range.Text, root.GetOffsetToPosition(range.Start), root.GetOffsetToPosition(range.End), range.Start.LogicalDirection, range.End.LogicalDirection),
            (initialStable, ReferenceEquals(oldStart, range.Start), ReferenceEquals(oldEnd, range.End)),
            (run.ContentStart.GetOffsetToPosition(oldStart), run.ContentStart.GetOffsetToPosition(oldEnd), oldStart.LogicalDirection, oldEnd.LogicalDirection),
            ObserveAnchors(run, anchors),
            error);
    }

    /// <summary>Creates every original text-boundary anchor in both gravities.</summary>
    /// <param name="run">The original hosted run.</param>
    /// <returns>The independent original boundary pointers.</returns>
    private static (int Offset, LogicalDirection Direction, TextPointer Pointer)[] CreateAnchors(Run run)
    {
        List<(int Offset, LogicalDirection Direction, TextPointer Pointer)> anchors = [];
        for (int offset = 0; offset <= OriginalText.Length; offset++)
        {
            foreach (var direction in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
            {
                anchors.Add((offset, direction, run.ContentStart.GetPositionAtOffset(offset, direction)!));
            }
        }

        return [.. anchors];
    }

    /// <summary>Captures every independent pointer after replacement.</summary>
    /// <param name="run">The original hosted run.</param>
    /// <param name="anchors">The original text-boundary anchors.</param>
    /// <returns>The original offsets, gravities, and final offsets.</returns>
    private static (int Original, LogicalDirection Gravity, int Offset)[] ObserveAnchors(Run run, (int Offset, LogicalDirection Direction, TextPointer Pointer)[] anchors)
    {
        var observations = new (int Original, LogicalDirection Gravity, int Offset)[anchors.Length];
        for (int index = 0; index < anchors.Length; index++)
        {
            var anchor = anchors[index];
            observations[index] = (anchor.Offset, anchor.Direction, run.ContentStart.GetOffsetToPosition(anchor.Pointer));
        }

        return observations;
    }

    /// <summary>Calculates the native two-phase deletion and gravity-aware insertion result.</summary>
    /// <param name="offset">The original run-relative anchor.</param>
    /// <param name="gravity">The anchor gravity.</param>
    /// <param name="lower">The lower replacement boundary.</param>
    /// <param name="upper">The upper replacement boundary.</param>
    /// <param name="length">The inserted UTF-16 length.</param>
    /// <returns>The native final run-relative anchor offset.</returns>
    private static int ReplacementOffset(int offset, LogicalDirection gravity, int lower, int upper, int length)
    {
        if (offset < lower)
        {
            return offset;
        }

        if (offset > upper)
        {
            return offset + length - (upper - lower);
        }

        return lower + (gravity == LogicalDirection.Forward ? length : 0);
    }

    /// <summary>Captures every native property callback and its visible graph, anchors, and range.</summary>
    /// <param name="mode">The callback exception or successful reentrant edit.</param>
    /// <returns>The ordered native-comparable trace.</returns>
    private static string CaptureCallbacks(string mode)
    {
        const double LayoutExtent = 500;
        const int Lower = 1;
        const int Upper = 3;
        var block = new TextBlock();
        var run = new Run("abcde");
        block.Inlines.Add(run);
        block.Measure(new(LayoutExtent, LayoutExtent));
        var root = block.ContentStart;
        var backward = run.ContentStart.GetPositionAtOffset(Lower, LogicalDirection.Backward)!;
        var forward = run.ContentStart.GetPositionAtOffset(Lower, LogicalDirection.Forward)!;
        var range = new TextRange(run.ContentStart.GetPositionAtOffset(Lower)!, run.ContentStart.GetPositionAtOffset(Upper)!);
        List<string> trace = [];
        var failure = new InvalidOperationException("handler failure");
        string Snapshot() => CaptureCallbackSnapshot(block, run, range, root, backward, forward);
        var changed = CreateCallbackObserver(mode, trace, Snapshot, () => ApplyReentrantMutation(mode, run, block, range, trace), failure);
        var runDescriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        var blockDescriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler runChanged = (_, _) => changed("run");
        EventHandler blockChanged = (_, _) => changed("block");
        runDescriptor.AddValueChanged(run, runChanged);
        blockDescriptor.AddValueChanged(block, blockChanged);
        try
        {
            trace.Add($"before: {Snapshot()}");
            ApplyCallbackReplacement(range, trace, failure);
            trace.Add($"after: {Snapshot()}");
            return string.Join('\n', trace);
        }
        finally
        {
            runDescriptor.RemoveValueChanged(run, runChanged);
            blockDescriptor.RemoveValueChanged(block, blockChanged);
        }
    }

    /// <summary>Creates one observer with native exception and reentrancy boundaries.</summary>
    /// <param name="mode">The callback scenario.</param>
    /// <param name="trace">The ordered trace.</param>
    /// <param name="snapshot">The physical state reader.</param>
    /// <param name="reenter">The nested edit to invoke once.</param>
    /// <param name="failure">The exact exception instance to publish.</param>
    /// <returns>The property callback observer.</returns>
    private static Action<string> CreateCallbackObserver(string mode, List<string> trace, Func<string> snapshot, Action reenter, Exception failure)
    {
        const int SecondNotification = 2;
        int count = 0;
        int[] sourceCounts = [0, 0];
        bool acted = false;
        return source =>
        {
            count++;
            int sourceIndex = source == "run" ? 0 : 1;
            sourceCounts[sourceIndex]++;
            trace.Add($"{count} {source}: {snapshot()}");
            bool first = string.Equals(mode, $"{source}-throw", StringComparison.Ordinal);
            bool second = string.Equals(mode, $"{source}-throw2", StringComparison.Ordinal) && sourceCounts[sourceIndex] == SecondNotification;
            if (first || second)
            {
                throw failure;
            }

            if (acted || !IsReentrantCallback(mode, source))
            {
                return;
            }

            acted = true;
            reenter();
        };
    }

    /// <summary>Recognizes the three successful native callback reentry boundaries.</summary>
    /// <param name="mode">The callback scenario.</param>
    /// <param name="source">The publishing property owner.</param>
    /// <returns>Whether to perform the nested edit now.</returns>
    private static bool IsReentrantCallback(string mode, string source) => mode switch
    {
        "run-run" or "run-range" => source == "run",
        "block-block" => source == "block",
        _ => false,
    };

    /// <summary>Performs and logs the exact nested native mutation.</summary>
    /// <param name="mode">The callback scenario.</param>
    /// <param name="run">The original run.</param>
    /// <param name="block">The original host.</param>
    /// <param name="range">The replacement range.</param>
    /// <param name="trace">The ordered callback trace.</param>
    private static void ApplyReentrantMutation(string mode, Run run, TextBlock block, TextRange range, List<string> trace)
    {
        if (mode == "run-run")
        {
            trace.Add("reenter run start");
            run.Text = NestedText;
            trace.Add("reenter run end");
            return;
        }

        if (mode == "run-range")
        {
            trace.Add("reenter range start");
            range.Text = NestedText;
            trace.Add("reenter range end");
            return;
        }

        if (mode == "block-block")
        {
            trace.Add("reenter block start");
            block.Text = NestedText;
            trace.Add("reenter block end");
            return;
        }

        throw new ArgumentException(UnknownCallback, nameof(mode));
    }

    /// <summary>Captures one physical callback state without changing its live anchors.</summary>
    /// <param name="block">The text host.</param>
    /// <param name="run">The original run.</param>
    /// <param name="range">The active replacement range.</param>
    /// <param name="root">The original host boundary.</param>
    /// <param name="backward">The independent backward anchor.</param>
    /// <param name="forward">The independent forward anchor.</param>
    /// <returns>The native-comparable callback snapshot.</returns>
    private static string CaptureCallbackSnapshot(TextBlock block, Run run, TextRange range, TextPointer root, TextPointer backward, TextPointer forward)
    {
        List<string> children = [];
        foreach (var inline in block.Inlines)
        {
            children.Add($"{inline.GetType().Name}:{(inline is Run child ? child.Text : string.Empty)}:same={ReferenceEquals(inline, run)}");
        }

        return $"block={block.Text} run={run.Text} range={range.Text} root={new TextRange(root, block.ContentEnd).Text} " +
            $"offsets={root.GetOffsetToPosition(backward)}/{root.GetOffsetToPosition(forward)} " +
            $"rangeOffsets={root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)} children={string.Join(',', children)}";
    }

    /// <summary>Records success or the exact exception from the replacement callback.</summary>
    /// <param name="range">The active replacement range.</param>
    /// <param name="trace">The ordered callback trace.</param>
    /// <param name="failure">The expected callback exception instance.</param>
    private static void ApplyCallbackReplacement(TextRange range, List<string> trace, Exception failure)
    {
        try
        {
            range.Text = "XYZ";
            trace.Add("returned");
        }
        catch (Exception error)
        {
            trace.Add($"caught {error.GetType().Name} same={ReferenceEquals(error, failure)} message={error.Message}");
        }
    }

    /// <summary>Gets the hard-asserted native callback oracle, including partial failed states.</summary>
    /// <param name="mode">The callback scenario.</param>
    /// <returns>The exact native trace.</returns>
    private static string ExpectedCallbacks(string mode)
    {
        const string Before = "before: block= run=abcde range=bc root=abcde offsets=2/2 rangeOffsets=2/4 children=Run:abcde:same=True";
        const string First = "1 run: block= run=ade range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True";
        const string Second = "2 block: block=ade run=ade range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True";
        const string Third = "3 block: block=aXYZde run=ade range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:ade:same=True";
        const string Fourth = "4 run: block=aXYZde run=aXYZde range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:aXYZde:same=True";
        const string Caught = "caught InvalidOperationException same=True message=handler failure";
        const string Collapsed = "range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True";
        string[] expected = mode switch
        {
            "normal" => [Before, First, Second, Third, Fourth, "returned", "after: block=aXYZde run=aXYZde range=XYZ root=aXYZde offsets=2/5 rangeOffsets=2/5 children=Run:aXYZde:same=True"],
            "run-throw" => [Before, First, Caught, $"after: block= run=ade {Collapsed}"],
            "block-throw" => [Before, First, Second, Caught, $"after: block=ade run=ade {Collapsed}"],
            "block-throw2" => [Before, First, Second, Third, Caught, "after: block=aXYZde run=ade range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:ade:same=True"],
            "run-throw2" => [Before, First, Second, Third, Fourth, Caught, "after: block=aXYZde run=aXYZde range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:aXYZde:same=True"],
            _ => throw new ArgumentException(UnknownCallback, nameof(mode)),
        };
        return string.Join('\n', expected);
    }

    /// <summary>Gets the exact native successful reentry transcripts, including final anchors and content.</summary>
    /// <param name="mode">The successful callback mutation.</param>
    /// <returns>The native callback and final-state oracle.</returns>
    private static string ExpectedReentrantCallbacks(string mode) =>
        (mode switch
        {
            "run-run" => """
                before: block= run=abcde range=bc root=abcde offsets=2/2 rangeOffsets=2/4 children=Run:abcde:same=True
                1 run: block= run=ade range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True
                reenter run start
                2 run: block= run=INNER range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:INNER:same=True
                reenter run end
                3 block: block=ade run=INNER range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:INNER:same=True
                4 block: block=aXYZde run=INNER range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:INNER:same=True
                5 run: block=aXYZde run=aXYZde range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:aXYZde:same=True
                returned
                after: block=aXYZde run=aXYZde range=XYZ root=aXYZde offsets=2/5 rangeOffsets=2/5 children=Run:aXYZde:same=True
                """,
            "run-range" => """
                before: block= run=abcde range=bc root=abcde offsets=2/2 rangeOffsets=2/4 children=Run:abcde:same=True
                1 run: block= run=ade range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True
                reenter range start
                2 block: block=aINNERde run=ade range= root=aINNERde offsets=2/7 rangeOffsets=2/2 children=Run:ade:same=True
                reenter range end
                3 block: block=aINNERde run=ade range=INNER root=aINNERde offsets=2/7 rangeOffsets=2/7 children=Run:ade:same=True
                4 block: block=aXYZINNERde run=ade range= root=aXYZINNERde offsets=2/10 rangeOffsets=2/2 children=Run:ade:same=True
                5 run: block=aXYZINNERde run=aXYZINNERde range= root=aXYZINNERde offsets=2/10 rangeOffsets=2/2 children=Run:aXYZINNERde:same=True
                returned
                after: block=aXYZINNERde run=aXYZINNERde range=XYZ root=aXYZINNERde offsets=2/10 rangeOffsets=2/5 children=Run:aXYZINNERde:same=True
                """,
            "block-block" => """
                before: block= run=abcde range=bc root=abcde offsets=2/2 rangeOffsets=2/4 children=Run:abcde:same=True
                1 run: block= run=ade range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True
                2 block: block=ade run=ade range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True
                reenter block start
                3 block: block=INNER run=ade range= root=ade offsets=2/2 rangeOffsets=2/2 children=Run:ade:same=True
                reenter block end
                4 block: block=aXYZde run=ade range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:ade:same=True
                5 run: block=aXYZde run=aXYZde range= root=aXYZde offsets=2/5 rangeOffsets=2/2 children=Run:aXYZde:same=True
                returned
                after: block=aXYZde run=aXYZde range=XYZ root=aXYZde offsets=2/5 rangeOffsets=2/5 children=Run:aXYZde:same=True
                """,
            _ => throw new ArgumentException(UnknownCallback, nameof(mode)),
        }).ReplaceLineEndings("\n");

    /// <summary>Runs the document operations on a fresh STA thread where supported.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The document operation.</param>
    /// <returns>The captured result.</returns>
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
    /// <param name="Run">The original run text and sole connected child identity.</param>
    /// <param name="Property">The host text property before and after replacement.</param>
    /// <param name="Range">The final range projection, symbol offsets, and endpoint gravities.</param>
    /// <param name="Identity">The initial stability and final original endpoint identities.</param>
    /// <param name="Saved">The saved endpoint offsets and original gravities.</param>
    /// <param name="Anchors">Every original run boundary in both gravities.</param>
    /// <param name="Error">The null rejection, if any.</param>
    private sealed record ReplacementObservation(
        (string Text, bool GraphPreserved) Run,
        (string Before, string After) Property,
        (string Text, int Start, int End, LogicalDirection StartGravity, LogicalDirection EndGravity) Range,
        (bool InitialStable, bool StartRetained, bool EndRetained) Identity,
        (int Start, int End, LogicalDirection StartGravity, LogicalDirection EndGravity) Saved,
        (int Original, LogicalDirection Gravity, int Offset)[] Anchors,
        ArgumentNullException? Error);
}
