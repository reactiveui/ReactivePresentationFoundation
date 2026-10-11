// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
#endif
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks adjacent-run range edits against native WPF on .NET 10 and .NET 11.</summary>
[NotInParallel]
public sealed class TextBlockAdjacentRunRangeParityTests
{
    /// <summary>The native False-False-0 callback transcript.</summary>
    private const string TailSuccess = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=b/2/3 saved=2/3 identity=True/True
        1 first: first=a/TextBlock second=cd/TextBlock host= range=/2/2 saved=2/2 identity=True/False
        2 first: first=acd/TextBlock second=cd/Run host= range=/2/2 saved=2/2 identity=True/False
        3 range: first=acd/TextBlock second=cd/null host= range=/2/2 saved=2/2 identity=True/False
        returned
        after: first=acd/TextBlock second=cd/null host= range=/2/2 saved=2/2 identity=True/False
        """;

    /// <summary>The native True-False-0 callback transcript.</summary>
    private const string WholeSuccess = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=ab/1/3 saved=1/3 identity=True/True
        1 first: first=/TextBlock second=cd/TextBlock host= range=/1/1 saved=1/1 identity=True/False
        2 range: first=/null second=cd/TextBlock host= range=/1/1 saved=0/0 identity=False/False
        returned
        after: first=/null second=cd/TextBlock host= range=/1/1 saved=0/0 identity=False/False
        """;

    /// <summary>The native False-False-1 callback transcript.</summary>
    private const string TailDeleteFailure = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=b/2/3 saved=2/3 identity=True/True
        1 first: first=a/TextBlock second=cd/TextBlock host= range=/2/2 saved=2/2 identity=True/False
        caught InvalidOperationException/True
        after: first=a/TextBlock second=cd/TextBlock host= range=/2/2 saved=2/2 identity=True/False
        """;

    /// <summary>The native True-False-1 callback transcript.</summary>
    private const string WholeDeleteFailure = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=ab/1/3 saved=1/3 identity=True/True
        1 first: first=/TextBlock second=cd/TextBlock host= range=/1/1 saved=1/1 identity=True/False
        caught InvalidOperationException/True
        after: first=/TextBlock second=cd/TextBlock host= range=/1/1 saved=1/1 identity=True/False
        """;

    /// <summary>The native False-False-2 callback transcript.</summary>
    private const string TailMergeFailure = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=b/2/3 saved=2/3 identity=True/True
        1 first: first=a/TextBlock second=cd/TextBlock host= range=/2/2 saved=2/2 identity=True/False
        2 first: first=acd/TextBlock second=cd/Run host= range=/2/2 saved=2/2 identity=True/False
        caught InvalidOperationException/True
        after: first=acd/TextBlock second=cd/Run host= range=/2/2 saved=2/2 identity=True/False
        """;

    /// <summary>The native False-True-0 callback transcript.</summary>
    private const string MeasuredTailSuccess = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=b/2/3 saved=2/3 identity=True/True
        1 first: first=a/TextBlock second=cd/TextBlock host= range=/2/2 saved=2/2 identity=True/False
        2 block: first=a/TextBlock second=cd/TextBlock host=acd range=/2/2 saved=2/2 identity=True/False
        3 block: first=a/null second=cd/TextBlock host=acd range=/2/2 saved=1/1 identity=False/False
        4 block: first=a/null second=cd/TextBlock host=acd range=/2/2 saved=1/1 identity=False/False
        5 block: first=a/null second=cd/TextBlock host=acd range=/2/2 saved=2/2 identity=False/False
        6 block: first=a/null second=cd/TextBlock host=acd range=/2/2 saved=2/2 identity=False/False
        7 first: first=acd/TextBlock second=cd/Run host=acd range=/2/2 saved=2/2 identity=False/False
        8 block: first=acd/TextBlock second=cd/null host=acd range=/2/2 saved=2/2 identity=False/False
        9 block: first=acd/TextBlock second=cd/null host=acd range=/2/2 saved=2/2 identity=False/False
        10 range: first=acd/TextBlock second=cd/null host=acd range=/2/2 saved=2/2 identity=False/False
        returned
        after: first=acd/TextBlock second=cd/null host=acd range=/2/2 saved=2/2 identity=False/False
        """;

    /// <summary>The native True-True-0 callback transcript.</summary>
    private const string MeasuredWholeSuccess = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=ab/1/3 saved=1/3 identity=True/True
        1 first: first=/TextBlock second=cd/TextBlock host= range=/1/1 saved=1/1 identity=True/False
        2 block: first=/TextBlock second=cd/TextBlock host=cd range=/1/1 saved=1/1 identity=True/False
        3 block: first=/null second=cd/TextBlock host=cd range=/1/1 saved=0/0 identity=False/False
        4 range: first=/null second=cd/TextBlock host=cd range=/1/1 saved=0/0 identity=False/False
        returned
        after: first=/null second=cd/TextBlock host=cd range=/1/1 saved=0/0 identity=False/False
        """;

    /// <summary>The native False-True-2 callback transcript.</summary>
    private const string MeasuredTailDeleteFailure = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=b/2/3 saved=2/3 identity=True/True
        1 first: first=a/TextBlock second=cd/TextBlock host= range=/2/2 saved=2/2 identity=True/False
        2 block: first=a/TextBlock second=cd/TextBlock host=acd range=/2/2 saved=2/2 identity=True/False
        caught InvalidOperationException/True
        after: first=a/TextBlock second=cd/TextBlock host=acd range=/2/2 saved=2/2 identity=True/False
        """;

    /// <summary>The native True-True-2 callback transcript.</summary>
    private const string MeasuredWholeDeleteFailure = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=ab/1/3 saved=1/3 identity=True/True
        1 first: first=/TextBlock second=cd/TextBlock host= range=/1/1 saved=1/1 identity=True/False
        2 block: first=/TextBlock second=cd/TextBlock host=cd range=/1/1 saved=1/1 identity=True/False
        caught InvalidOperationException/True
        after: first=/TextBlock second=cd/TextBlock host=cd range=/1/1 saved=1/1 identity=True/False
        """;

    /// <summary>The native False-True-3 callback transcript.</summary>
    private const string MeasuredTailUnwrapFailure = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=b/2/3 saved=2/3 identity=True/True
        1 first: first=a/TextBlock second=cd/TextBlock host= range=/2/2 saved=2/2 identity=True/False
        2 block: first=a/TextBlock second=cd/TextBlock host=acd range=/2/2 saved=2/2 identity=True/False
        3 block: first=a/null second=cd/TextBlock host=acd range=/2/2 saved=1/1 identity=False/False
        caught InvalidOperationException/True
        after: first=a/null second=cd/TextBlock host=acd range=/2/2 saved=1/1 identity=False/False
        """;

    /// <summary>The native True-True-3 callback transcript.</summary>
    private const string MeasuredWholeDetachFailure = """
        before: first=ab/TextBlock second=cd/TextBlock host= range=ab/1/3 saved=1/3 identity=True/True
        1 first: first=/TextBlock second=cd/TextBlock host= range=/1/1 saved=1/1 identity=True/False
        2 block: first=/TextBlock second=cd/TextBlock host=cd range=/1/1 saved=1/1 identity=True/False
        3 block: first=/null second=cd/TextBlock host=cd range=/1/1 saved=0/0 identity=False/False
        caught InvalidOperationException/True
        after: first=/null second=cd/TextBlock host=cd range=/1/1 saved=0/0 identity=False/False
        """;

    /// <summary>The exact native extraction-phase typed and nongeneric iterator transcript.</summary>
    private const string EnumerationTranscript = """
        before graph=R2(p)|R0(ab)|R1(cd) first=ab/TextBlock second=cd/TextBlock host= range=5/6
        callback 1 graph=R2(p)|R0(a)|R1(cd) first=a/TextBlock second=cd/TextBlock host=pacd range=5/5
        callback 2 graph=THREW:InvalidCastException first=a/null second=cd/TextBlock host=pacd range=5/5
        typed MoveNext=True
        typed Current=Run:p
        typed MoveNext threw InvalidCastException
        nongeneric MoveNext=True
        nongeneric Current=Run:p
        nongeneric MoveNext=True
        nongeneric Current=String:a
        nongeneric MoveNext=True
        nongeneric Current=Run:cd
        nongeneric MoveNext=False
        callback 3 graph=THREW:InvalidCastException first=a/null second=cd/TextBlock host=pacd range=5/5
        callback 4 graph=R2(p)|R0(a) first=a/null second=cd/TextBlock host=pacd range=5/5
        callback 5 graph=R2(p)|R0(a) first=a/null second=cd/TextBlock host=pacd range=5/5
        callback 6 graph=R2(p)|R0(acd) first=acd/TextBlock second=cd/null host=pacd range=5/5
        callback 7 graph=R2(p)|R0(acd) first=acd/TextBlock second=cd/null host=pacd range=5/5
        range changed graph=R2(p)|R0(acd) first=acd/TextBlock second=cd/null host=pacd range=5/5
        returned graph=R2(p)|R0(acd) first=acd/TextBlock second=cd/null host=pacd range=5/5
        """;

    /// <summary>The original native anchor state after text deletion.</summary>
    private const string DeletedReuseAnchors = "0/TextBlock/Backward|0/TextBlock/Forward|1/Run/Backward|1/Run/Forward|2/Run/Backward|2/Run/Forward|2/Run/Backward|2/Run/Forward|3/TextBlock/Backward|3/TextBlock/Forward|4/Run/Backward|4/Run/Forward|5/Run/Backward|5/Run/Forward|6/Run/Backward|6/Run/Forward|7/TextBlock/Backward|7/TextBlock/Forward";

    /// <summary>The native host anchors retained independently from the extracted run.</summary>
    private const string ExtractedReuseAnchors = "0/TextBlock/Backward|0/TextBlock/Forward|0/TextBlock/Backward|0/TextBlock/Forward|1/TextBlock/Backward|1/TextBlock/Forward|1/TextBlock/Backward|1/TextBlock/Forward|1/TextBlock/Backward|1/TextBlock/Forward|2/Run/Backward|2/Run/Forward|3/Run/Backward|3/Run/Forward|4/Run/Backward|4/Run/Forward|5/TextBlock/Backward|5/TextBlock/Forward";

    /// <summary>The callback immediately after deletion.</summary>
    private const int DeletionPublication = 2;

    /// <summary>The callback after the measured run wrapper is removed.</summary>
    private const int WrapperPublication = 3;

    /// <summary>The identity assigned to the third original sibling.</summary>
    private const int ThirdRunIdentity = 2;
#if !RPF_NATIVE_ORACLE
    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;
#endif

    /// <summary>Gets the endpoint order and gravity combinations for the four native edit cases.</summary>
    /// <returns>The native adjacent-run edit inputs.</returns>
    public static IEnumerable<(bool Whole, string Value, LogicalDirection Lower, LogicalDirection Upper, bool Reverse)> Cases()
    {
        foreach (bool whole in new[] { false, true })
        {
            foreach (string value in new[] { string.Empty, "X" })
            {
                foreach (var lower in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
                {
                    foreach (var upper in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
                    {
                        foreach (bool reverse in new[] { false, true })
                        {
                            yield return (whole, value, lower, upper, reverse);
                        }
                    }
                }
            }
        }
    }

    /// <summary>Preserves native retained-run identity, saved endpoints, every symbol anchor, and range events.</summary>
    /// <param name="whole">Whether to select the whole first run or its final character.</param>
    /// <param name="value">The replacement text.</param>
    /// <param name="lower">The lower input pointer gravity.</param>
    /// <param name="upper">The upper input pointer gravity.</param>
    /// <param name="reverse">Whether to reverse the constructor arguments.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task AdjacentRunReplacementMatchesNativeState(bool whole, string value, LogicalDirection lower, LogicalDirection upper, bool reverse)
    {
        var actual = await OnSta(() => Capture(whole, value, "plain", lower, upper, reverse));
        await Assert.That(actual).IsEqualTo(ExpectedReplacement(whole, value));
    }

    /// <summary>Preserves native formatting barriers, the third sibling, and span ownership.</summary>
    /// <param name="mode">The adjacent-run topology.</param>
    /// <param name="whole">Whether to remove the first run's entire content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("format", false)]
    [Arguments("format", true)]
    [Arguments("equal-format", false)]
    [Arguments("equal-format", true)]
    [Arguments("third", false)]
    [Arguments("third", true)]
    public async Task AdjacentRunDeletionMatchesNativeTopology(string mode, bool whole)
    {
        var actual = await OnSta(() => Capture(whole, string.Empty, mode, LogicalDirection.Forward, LogicalDirection.Forward, false));
        await Assert.That(actual).IsEqualTo(ExpectedTopology(mode, whole));
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Provides deterministic text measurement for layout callbacks.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>Checks native callbacks and exact partial state after publication failures.</summary>
    /// <param name="whole">Whether the whole first run is selected.</param>
    /// <param name="measured">Whether layout activates host text publication.</param>
    /// <param name="throwAt">The callback number that throws, or zero for success.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, 0)]
    [Arguments(true, false, 0)]
    [Arguments(false, false, 1)]
    [Arguments(true, false, 1)]
    [Arguments(false, false, 2)]
    [Arguments(false, true, 0)]
    [Arguments(true, true, 0)]
    [Arguments(false, true, 1)]
    [Arguments(true, true, 1)]
    [Arguments(false, true, 2)]
    [Arguments(true, true, 2)]
    [Arguments(false, true, 3)]
    [Arguments(true, true, 3)]
    public async Task AdjacentRunDeletionCallbacksMatchNativeState(bool whole, bool measured, int throwAt)
    {
        var actual = await OnSta(() => CaptureCallbacks(whole, measured, throwAt));
        await Assert.That(actual).IsEqualTo(ExpectedCallbacks(whole, measured, throwAt));
    }

    /// <summary>Observes native collection enumeration while a run wrapper is extracted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InlineEnumerationDuringShellExtractionMatchesNativeState()
    {
        var actual = await OnSta(CaptureEnumeration);
        await Assert.That(actual).IsEqualTo(EnumerationTranscript.ReplaceLineEndings("\n"));
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Checks safe continuation after unrelated sibling edits and rejection after adjacent-run removal.</summary>
    /// <remarks>These are RPF robustness cases; native WPF fails fast for these callback edits.</remarks>
    /// <param name="mode">The sibling edit performed during shell extraction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("insert")]
    [Arguments("remove")]
    [Arguments("remove-second")]
    public async Task ExtractionSiblingMutationPreservesUnrelatedRuns(string mode)
    {
        var actual = await OnSta(() => CaptureSiblingMutation(mode));
        if (mode == "remove-second")
        {
            await Assert.That(actual.Error).IsTypeOf<ArgumentException>();
            await Assert.That(actual.Error!.Message).IsEqualTo("TextPointer is not in the TextTree associated with this object.");
            await Assert.That(actual.FirstText).IsEqualTo("a");
            await Assert.That(actual.FirstDetached).IsTrue();
            await Assert.That(actual.SecondDetached).IsTrue();
            await Assert.That(actual.Changes).IsEqualTo(0);
            return;
        }

        await Assert.That(actual.Error).IsNull();
        await Assert.That(actual.Graph).IsEqualTo(mode == "insert" ? "R2(prefix)|R2(p)|R0(acd)" : "R0(acd)");
        await Assert.That(actual.FirstText).IsEqualTo("acd");
        await Assert.That(actual.FirstDetached).IsFalse();
        await Assert.That(actual.SecondDetached).IsTrue();
        await Assert.That(actual.Changes).IsEqualTo(1);
    }
#endif

    /// <summary>Reuses the truly detached run after an extraction callback fails, preserving old bare text and anchors.</summary>
    /// <param name="cached">Whether the run text was materialized before extraction.</param>
    /// <param name="measured">Whether both hosts are measured after reuse and mutation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ExtractedRunReuseAfterFailureMatchesNativeState(bool cached, bool measured)
    {
        var actual = await OnSta(() => CaptureExtractedRunReuse(cached, measured));
        await Assert.That(actual).IsEqualTo(ExpectedExtractedRunReuse(cached, measured));
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Rejects attaching a physically owned run while expanded-shell publication hides its public parent.</summary>
    /// <remarks>This is an RPF robustness check; native callback mutation can corrupt document trees.</remarks>
    /// <param name="siblingRelative">Whether to use sibling-relative insertion instead of Add.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExpandedShellMoveRejectsPhysicalDoubleOwnership(bool siblingRelative)
    {
        var actual = await OnSta(() => CaptureExpandedShellMove(siblingRelative));
        if (siblingRelative)
        {
            await Assert.That(actual.Error).IsTypeOf<ArgumentException>();
            await Assert.That(actual.Error!.Message).IsEqualTo("The new element already belongs to a tree.");
        }
        else
        {
            await Assert.That(actual.Error).IsTypeOf<InvalidOperationException>();
            await Assert.That(actual.Error!.Message).IsEqualTo("A document element already has an owner.");
        }

        await Assert.That(actual.PubliclyDetached).IsTrue();
        await Assert.That(actual.DuringOwnership).IsTrue();
        await Assert.That(actual.FinalOwnership).IsTrue();
        await Assert.That(actual.OriginalText).IsEqualTo("acd");
        await Assert.That(actual.DestinationText).IsEqualTo("keep");
        await Assert.That(actual.Changes).IsEqualTo(1);
    }
#endif

    /// <summary>Captures every public live document value before crossing the owning STA boundary.</summary>
    /// <param name="whole">Whether to select all first-run content.</param>
    /// <param name="value">The replacement text.</param>
    /// <param name="mode">The topology and formatting selector.</param>
    /// <param name="lowerGravity">The lower input pointer gravity.</param>
    /// <param name="upperGravity">The upper input pointer gravity.</param>
    /// <param name="reverse">Whether to reverse the constructor inputs.</param>
    /// <returns>The exact native-comparable snapshot.</returns>
    private static string Capture(bool whole, string value, string mode, LogicalDirection lowerGravity, LogicalDirection upperGravity, bool reverse)
    {
        var first = new Run("ab");
        var second = new Run("cd");
        var block = CreateHost(first, second, mode);
        var root = block.ContentStart;
        var anchors = new List<TextPointer>();
        int extent = root.GetOffsetToPosition(block.ContentEnd);
        for (int offset = 0; offset <= extent; offset++)
        {
            anchors.Add(root.GetPositionAtOffset(offset, LogicalDirection.Backward)!);
            anchors.Add(root.GetPositionAtOffset(offset, LogicalDirection.Forward)!);
        }

        var lower = first.ContentStart.GetPositionAtOffset(whole ? 0 : 1, lowerGravity)!;
        var upper = first.ContentEnd.GetPositionAtOffset(0, upperGravity)!;
        var range = new TextRange(reverse ? upper : lower, reverse ? lower : upper);
        var savedStart = range.Start;
        var savedEnd = range.End;
        int changes = 0;
        range.Changed += (_, _) => changes++;
        range.Text = value;
        string graph = Graph(block.Inlines, first, second);
        string result = $"graph={graph} first={first.Text}/{ParentName(first.Parent)} second={second.Text}/{ParentName(second.Parent)} " +
            $"range={range.Text}/{root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)} " +
            $"saved={root.GetOffsetToPosition(savedStart)}/{root.GetOffsetToPosition(savedEnd)} " +
            $"identity={ReferenceEquals(savedStart, range.Start)}/{ReferenceEquals(savedEnd, range.End)} " +
            $"gravity={range.Start.LogicalDirection}/{range.End.LogicalDirection} changed={changes}";
        var positions = new List<string>();
        foreach (var pointer in anchors)
        {
            positions.Add($"{root.GetOffsetToPosition(pointer)}/{ParentName(pointer.Parent)}");
        }

        return $"{result}\n{string.Join('|', positions)}";
    }

    /// <summary>Builds one explicitly probed native inline topology.</summary>
    /// <param name="first">The selected original run.</param>
    /// <param name="second">The following original run.</param>
    /// <param name="mode">The topology selector.</param>
    /// <returns>The populated text host.</returns>
    private static TextBlock CreateHost(Run first, Run second, string mode)
    {
        var block = new TextBlock();
        if (mode is "format" or "equal-format")
        {
            first.FontWeight = FontWeights.Bold;
        }

        if (mode == "equal-format")
        {
            second.FontWeight = FontWeights.Bold;
        }

        if (mode == "span")
        {
            var span = new Span(first);
            span.Inlines.Add(second);
            block.Inlines.Add(span);
            return block;
        }

        if (mode == "span-first")
        {
            block.Inlines.Add(new Span(first));
            block.Inlines.Add(second);
            return block;
        }

        block.Inlines.Add(first);
        if (mode == "split-span")
        {
            block.Inlines.Add(new Span(second));
            return block;
        }

        block.Inlines.Add(second);
        if (mode == "third")
        {
            block.Inlines.Add(new Run("ef"));
        }

        return block;
    }

    /// <summary>Captures physical inline identity and nested ownership without flattening the collection.</summary>
    /// <param name="inlines">The current collection.</param>
    /// <param name="first">The first original run.</param>
    /// <param name="second">The second original run.</param>
    /// <returns>The exact physical inline graph.</returns>
    private static string Graph(InlineCollection inlines, Run first, Run second)
    {
        var children = new List<string>();
        foreach (Inline inline in inlines)
        {
            children.Add(inline switch
            {
                Run run => $"R{RunIdentity(run, first, second)}({run.Text})",
                Span span => $"S[{Graph(span.Inlines, first, second)}]",
                _ => inline.GetType().Name,
            });
        }

        return string.Join('|', children);
    }

    /// <summary>Identifies a run by its original physical identity.</summary>
    /// <param name="run">The observed run.</param>
    /// <param name="first">The first original run.</param>
    /// <param name="second">The second original run.</param>
    /// <returns>The original sibling index.</returns>
    private static int RunIdentity(Run run, Run first, Run second)
    {
        if (ReferenceEquals(run, first))
        {
            return 0;
        }

        return ReferenceEquals(run, second) ? 1 : ThirdRunIdentity;
    }

    /// <summary>Gets the public parent kind for attached and detached symbols.</summary>
    /// <param name="parent">The observed parent.</param>
    /// <returns>The parent type or null marker.</returns>
    private static string ParentName(object? parent) => parent?.GetType().Name ?? "null";

    /// <summary>Runs document operations on their owning STA where supported.</summary>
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

    /// <summary>Gets the four exact native adjacent-run replacement snapshots.</summary>
    /// <param name="whole">Whether all first-run content was selected.</param>
    /// <param name="value">The replacement text.</param>
    /// <returns>The native graph, range, and symbol-anchor state.</returns>
    private static string ExpectedReplacement(bool whole, string value) => (whole, value.Length == 0) switch
    {
        (false, false) => "graph=R0(aX)|R1(cd) first=aX/TextBlock second=cd/TextBlock range=X/2/3 saved=2/3 identity=False/False gravity=Backward/Forward changed=1\n" +
            "0/TextBlock|0/TextBlock|1/Run|1/Run|2/Run|3/Run|2/Run|3/Run|4/TextBlock|4/TextBlock|5/Run|5/Run|6/Run|6/Run|7/Run|7/Run|8/TextBlock|8/TextBlock",
        (false, true) => "graph=R0(acd) first=acd/TextBlock second=/null range=/2/2 saved=2/2 identity=True/False gravity=Backward/Backward changed=1\n" +
            "0/TextBlock|1/Run|0/TextBlock|1/Run|2/Run|2/Run|2/Run|2/Run|2/Run|2/Run|2/Run|2/Run|3/Run|3/Run|4/Run|4/Run|4/Run|5/TextBlock",
        (true, false) => "graph=R0(X)|R1(cd) first=X/TextBlock second=cd/TextBlock range=X/1/2 saved=1/2 identity=False/False gravity=Backward/Forward changed=1\n" +
            "0/TextBlock|0/TextBlock|1/Run|2/Run|1/Run|2/Run|1/Run|2/Run|3/TextBlock|3/TextBlock|4/Run|4/Run|5/Run|5/Run|6/Run|6/Run|7/TextBlock|7/TextBlock",
        (true, true) => "graph=R1(cd) first=/null second=cd/TextBlock range=/1/1 saved=0/0 identity=False/False gravity=Backward/Backward changed=1\n" +
            "0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|1/Run|1/Run|2/Run|2/Run|3/Run|3/Run|4/TextBlock|4/TextBlock",
    };

    /// <summary>Gets native formatting, sibling, and nested-owner deletion snapshots.</summary>
    /// <param name="mode">The topology selector.</param>
    /// <param name="whole">Whether all first-run content was selected.</param>
    /// <returns>The native graph, range, and symbol-anchor state.</returns>
    private static string ExpectedTopology(string mode, bool whole) => (mode, whole) switch
    {
        ("equal-format", _) or ("format", true) => ExpectedReplacement(whole, string.Empty),
        ("format", false) => "graph=R0(a)|R1(cd) first=a/TextBlock second=cd/TextBlock range=/2/2 saved=2/2 identity=True/False gravity=Backward/Backward changed=1\n" +
            "0/TextBlock|0/TextBlock|1/Run|1/Run|2/Run|2/Run|2/Run|2/Run|3/TextBlock|3/TextBlock|4/Run|4/Run|5/Run|5/Run|6/Run|6/Run|7/TextBlock|7/TextBlock",
        ("third", false) => "graph=R0(acd)|R2(ef) first=acd/TextBlock second=/null range=/2/2 saved=2/2 identity=True/False gravity=Backward/Backward changed=1\n" +
            "0/TextBlock|1/Run|0/TextBlock|1/Run|2/Run|2/Run|2/Run|2/Run|2/Run|2/Run|2/Run|2/Run|3/Run|3/Run|4/Run|4/Run|4/Run|5/TextBlock|6/Run|6/Run|7/Run|7/Run|8/Run|8/Run|9/TextBlock|9/TextBlock",
        ("third", true) => "graph=R1(cd)|R2(ef) first=/null second=cd/TextBlock range=/1/1 saved=0/0 identity=False/False gravity=Backward/Backward changed=1\n" +
            "0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|0/TextBlock|1/Run|1/Run|2/Run|2/Run|3/Run|3/Run|4/TextBlock|4/TextBlock|5/Run|5/Run|6/Run|6/Run|7/Run|7/Run|8/TextBlock|8/TextBlock",
        _ => throw new ArgumentException("Unknown native topology.", nameof(mode)),
    };

    /// <summary>Records publication without enumerating native intermediate transfer trees.</summary>
    /// <param name="whole">Whether the first run is fully selected.</param>
    /// <param name="measured">Whether the text host participates in layout.</param>
    /// <param name="throwAt">The callback that fails, or zero.</param>
    /// <returns>The ordered callback and final-state transcript.</returns>
    private static string CaptureCallbacks(bool whole, bool measured, int throwAt)
    {
        const double LayoutExtent = 300;
        var block = new TextBlock();
        var first = new Run("ab");
        var second = new Run("cd");
        block.Inlines.Add(first);
        block.Inlines.Add(second);
        if (measured)
        {
            block.Measure(new(LayoutExtent, LayoutExtent));
        }

        var root = block.ContentStart;
        var range = new TextRange(first.ContentStart.GetPositionAtOffset(whole ? 0 : 1)!, first.ContentEnd);
        var savedStart = range.Start;
        var savedEnd = range.End;
        var trace = new List<string>();
        var failure = new InvalidOperationException("handler failure");
        int count = 0;
        string State() => $"first={first.Text}/{ParentName(first.Parent)} second={second.Text}/{ParentName(second.Parent)} host={block.Text} " +
            $"range={range.Text}/{root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)} " +
            $"saved={root.GetOffsetToPosition(savedStart)}/{root.GetOffsetToPosition(savedEnd)} " +
            $"identity={ReferenceEquals(savedStart, range.Start)}/{ReferenceEquals(savedEnd, range.End)}";
        void Record(string source)
        {
            count++;
            trace.Add($"{count} {source}: {State()}");
            if (count != throwAt)
            {
                return;
            }

            throw failure;
        }

        var runDescriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        var blockDescriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler firstChanged = (_, _) => Record("first");
        EventHandler secondChanged = (_, _) => Record("second");
        EventHandler blockChanged = (_, _) => Record("block");
        EventHandler rangeChanged = (_, _) => Record("range");
        runDescriptor.AddValueChanged(first, firstChanged);
        runDescriptor.AddValueChanged(second, secondChanged);
        blockDescriptor.AddValueChanged(block, blockChanged);
        range.Changed += rangeChanged;
        trace.Add($"before: {State()}");
        ApplyDeletion(range, trace, failure);
        runDescriptor.RemoveValueChanged(first, firstChanged);
        runDescriptor.RemoveValueChanged(second, secondChanged);
        blockDescriptor.RemoveValueChanged(block, blockChanged);
        range.Changed -= rangeChanged;
        trace.Add($"after: {State()}");
        return string.Join('\n', trace);
    }

    /// <summary>Applies deletion and records the exact callback exception identity.</summary>
    /// <param name="range">The active range.</param>
    /// <param name="trace">The callback transcript.</param>
    /// <param name="failure">The expected publication failure.</param>
    private static void ApplyDeletion(TextRange range, List<string> trace, Exception failure)
    {
        try
        {
            range.Text = string.Empty;
            trace.Add("returned");
        }
        catch (Exception error)
        {
            trace.Add($"caught {error.GetType().Name}/{ReferenceEquals(error, failure)}");
        }
    }

    /// <summary>Captures safe native enumeration failures during each measured host callback.</summary>
    /// <returns>The ordered callback transcript and final state.</returns>
    private static string CaptureEnumeration()
    {
        const double LayoutExtent = 300;
        var block = new TextBlock();
        var first = new Run("ab");
        var second = new Run("cd");
        block.Inlines.Add(new Run("p"));
        block.Inlines.Add(first);
        block.Inlines.Add(second);
        block.Measure(new(LayoutExtent, LayoutExtent));
        var root = block.ContentStart;
        var range = new TextRange(first.ContentStart.GetPositionAtOffset(1)!, first.ContentEnd);
        var trace = new List<string>();
        int callbacks = 0;
        string State() => $"graph={ObserveEnumeration(block, first, second)} first={first.Text}/{ParentName(first.Parent)} " +
            $"second={second.Text}/{ParentName(second.Parent)} host={block.Text} " +
            $"range={root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)}";
        var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler handler = (_, _) =>
        {
            callbacks++;
            trace.Add($"callback {callbacks} {State()}");
            if (callbacks != DeletionPublication)
            {
                return;
            }

            trace.Add(ObserveExtractionEnumerators(block.Inlines));
        };
        descriptor.AddValueChanged(block, handler);
        range.Changed += (_, _) => trace.Add($"range changed {State()}");
        trace.Add($"before {State()}");
        try
        {
            range.Text = string.Empty;
            trace.Add($"returned {State()}");
        }
        finally
        {
            descriptor.RemoveValueChanged(block, handler);
        }

        return string.Join('\n', trace);
    }

    /// <summary>Records the native invalid-cast result without mutating an intermediate transfer tree.</summary>
    /// <param name="block">The text host.</param>
    /// <param name="first">The selected original run.</param>
    /// <param name="second">The following original run.</param>
    /// <returns>The inline graph or the exact native enumeration failure kind.</returns>
    private static string ObserveEnumeration(TextBlock block, Run first, Run second)
    {
        try
        {
            return Graph(block.Inlines, first, second);
        }
        catch (InvalidCastException)
        {
            return "THREW:InvalidCastException";
        }
    }

    /// <summary>Records explicit typed and nongeneric enumeration at shell extraction.</summary>
    /// <param name="inlines">The extraction-phase inline collection.</param>
    /// <returns>The exact MoveNext and Current observations.</returns>
    private static string ObserveExtractionEnumerators(InlineCollection inlines)
    {
        string typed = ObserveIterator(inlines.GetEnumerator(), "typed");
        var nongeneric = ((System.Collections.IEnumerable)inlines).GetEnumerator();
        return $"{typed}\n{ObserveIterator(nongeneric, nameof(nongeneric))}";
    }

    /// <summary>Distinguishes a native MoveNext failure from Current projection.</summary>
    /// <param name="enumerator">The collection enumerator.</param>
    /// <param name="name">The native enumerator kind.</param>
    /// <returns>The ordered native iterator operations.</returns>
    private static string ObserveIterator(System.Collections.IEnumerator enumerator, string name)
    {
        var trace = new List<string>();
        try
        {
            while (true)
            {
                bool next;
                try
                {
                    next = enumerator.MoveNext();
                }
                catch (InvalidCastException)
                {
                    trace.Add($"{name} MoveNext threw InvalidCastException");
                    break;
                }

                trace.Add($"{name} MoveNext={next}");
                if (!next)
                {
                    break;
                }

                var value = enumerator.Current;
                trace.Add($"{name} Current={value?.GetType().Name}:{(value is Run run ? run.Text : value)}");
            }
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }

        return string.Join('\n', trace);
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Captures safe callback mutation without applying native fail-fast operations in the oracle.</summary>
    /// <param name="mode">The sibling mutation.</param>
    /// <returns>The exact failure, surviving graph, original ownership, and range event count.</returns>
    private static (Exception? Error, string Graph, string FirstText, bool FirstDetached, bool SecondDetached, int Changes) CaptureSiblingMutation(string mode)
    {
        const double LayoutExtent = 300;
        var preceding = new Run("p");
        var first = new Run("ab");
        var second = new Run("cd");
        var block = new TextBlock(preceding);
        block.Inlines.Add(first);
        block.Inlines.Add(second);
        block.Measure(new(LayoutExtent, LayoutExtent));
        var range = new TextRange(first.ContentStart.GetPositionAtOffset(1)!, first.ContentEnd);
        int callbacks = 0;
        int changes = 0;
        range.Changed += (_, _) => changes++;
        var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler handler = (_, _) =>
        {
            callbacks++;
            if (callbacks == 1)
            {
                _ = first.Text;
            }

            if (callbacks != DeletionPublication)
            {
                return;
            }

            MutateSibling(block, preceding, second, mode);
        };
        descriptor.AddValueChanged(block, handler);
        Exception? failure = null;
        try
        {
            range.Text = string.Empty;
        }
        catch (Exception error)
        {
            failure = error;
        }
        finally
        {
            descriptor.RemoveValueChanged(block, handler);
        }

        return (failure, failure is null ? Graph(block.Inlines, first, second) : string.Empty,
            first.Text, first.Parent is null, second.Parent is null, changes);
    }

    /// <summary>Performs one explicitly scoped sibling edit in the publication callback.</summary>
    /// <param name="block">The text host.</param>
    /// <param name="preceding">The unrelated original sibling.</param>
    /// <param name="second">The original following run.</param>
    /// <param name="mode">The mutation selector.</param>
    private static void MutateSibling(TextBlock block, Run preceding, Run second, string mode)
    {
        if (mode == "insert")
        {
            block.Inlines.InsertBefore(preceding, new Run("prefix"));
            return;
        }

        _ = block.Inlines.Remove(mode == "remove" ? preceding : second);
    }
#endif

    /// <summary>Captures detached reuse after the original edit has unwound its throwing callback.</summary>
    /// <param name="cached">Whether the first callback materializes the run text.</param>
    /// <param name="measured">Whether to measure both hosts after each reuse edit.</param>
    /// <returns>The native-comparable callback, ownership, and anchor transcript.</returns>
    private static string CaptureExtractedRunReuse(bool cached, bool measured)
    {
        const double LayoutExtent = 300;
        var block = new TextBlock();
        var other = new TextBlock();
        var first = new Run("ab");
        block.Inlines.Add(first);
        block.Inlines.Add(new Run("cd"));
        block.Measure(new(LayoutExtent, LayoutExtent));
        var root = block.ContentStart;
        var anchors = CreateReuseAnchors(block);
        var range = new TextRange(first.ContentStart.GetPositionAtOffset(1)!, first.ContentEnd);
        var start = range.Start;
        var end = range.End;
        var trace = new List<string>();
        var failure = new InvalidOperationException("extraction failure");
        int callbacks = 0;
        int changes = 0;
        range.Changed += (_, _) => changes++;
        string State() => $"first={first.Text}/{ParentName(first.Parent)}/other={ReferenceEquals(first.Parent, other)} old={block.Text} new={other.Text} " +
            $"raw={root.GetTextInRun(LogicalDirection.Forward)}/extent={root.GetOffsetToPosition(block.ContentEnd)} saved={root.GetOffsetToPosition(start)}/{root.GetOffsetToPosition(end)} " +
            $"range={root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)} changes={changes} anchors={ObserveReuseAnchors(root, anchors)}";
        var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler handler = (_, _) =>
        {
            callbacks++;
            if (callbacks == 1)
            {
                if (cached)
                {
                    _ = first.Text;
                }

                trace.Add($"callback 1 old={block.Text} parent={ParentName(first.Parent)} anchors={ObserveReuseAnchors(root, anchors)}");
                return;
            }

            trace.Add($"callback {callbacks} {State()}");
            throw failure;
        };
        descriptor.AddValueChanged(block, handler);
        ApplyDeletion(range, trace, failure);
        descriptor.RemoveValueChanged(block, handler);
        trace.Add($"failed {State()}");
        other.Inlines.Add(first);
        MeasureReuseHosts(block, other, measured);
        trace.Add($"added {State()} firstExtent={first.ContentStart.GetOffsetToPosition(first.ContentEnd)}");
        first.Text = "XYZ";
        MeasureReuseHosts(block, other, measured);
        trace.Add($"mutated {State()} firstExtent={first.ContentStart.GetOffsetToPosition(first.ContentEnd)}");
        return string.Join('\n', trace);
    }

    /// <summary>Captures every original host symbol in both logical directions.</summary>
    /// <param name="block">The original text host.</param>
    /// <returns>The independent live host pointers.</returns>
    private static List<TextPointer> CreateReuseAnchors(TextBlock block)
    {
        var root = block.ContentStart;
        var anchors = new List<TextPointer>();
        int extent = root.GetOffsetToPosition(block.ContentEnd);
        for (int offset = 0; offset <= extent; offset++)
        {
            anchors.Add(root.GetPositionAtOffset(offset, LogicalDirection.Backward)!);
            anchors.Add(root.GetPositionAtOffset(offset, LogicalDirection.Forward)!);
        }

        return anchors;
    }

    /// <summary>Observes original pointers without creating a range across native bare host text.</summary>
    /// <param name="root">The original host boundary.</param>
    /// <param name="anchors">The independent original pointers.</param>
    /// <returns>The exact offsets, public parent kinds, and retained gravities.</returns>
    private static string ObserveReuseAnchors(TextPointer root, List<TextPointer> anchors)
    {
        var positions = new List<string>();
        foreach (var pointer in anchors)
        {
            positions.Add($"{root.GetOffsetToPosition(pointer)}/{ParentName(pointer.Parent)}/{pointer.LogicalDirection}");
        }

        return string.Join('|', positions);
    }

    /// <summary>Checks native layout remains supported for the old bare-text host and reused run host.</summary>
    /// <param name="original">The original bare-text host.</param>
    /// <param name="destination">The host receiving the truly detached run.</param>
    /// <param name="measured">Whether to perform layout.</param>
    private static void MeasureReuseHosts(TextBlock original, TextBlock destination, bool measured)
    {
        const double LayoutExtent = 300;
        if (!measured)
        {
            return;
        }

        original.Measure(new(LayoutExtent, LayoutExtent));
        destination.Measure(new(LayoutExtent, LayoutExtent));
    }

    /// <summary>Gets fixed native detached-reuse states for both cached text and layout combinations.</summary>
    /// <param name="cached">Whether the original text cache was materialized.</param>
    /// <param name="measured">Whether destination layout preceded its text edit.</param>
    /// <returns>The exact native callback and reuse transcript.</returns>
    private static string ExpectedExtractedRunReuse(bool cached, bool measured)
    {
        string cachedText = cached ? "a" : string.Empty;
        string newText = measured ? "XYZ" : string.Empty;
        const string Anchors = $"raw=a/extent=5 saved=1/1 range=2/2 changes=0 anchors={ExtractedReuseAnchors}";
        string detached = $"first={cachedText}/null/other=False old=acd new= {Anchors}";
        string[] expected =
        [
            $"callback 1 old=acd parent=TextBlock anchors={DeletedReuseAnchors}",
            $"callback 2 {detached}",
            "caught InvalidOperationException/True",
            $"failed {detached}",
            $"added first={cachedText}/TextBlock/other=True old=acd new= {Anchors} firstExtent=0",
            $"mutated first=XYZ/TextBlock/other=True old=acd new={newText} {Anchors} firstExtent=3",
        ];
        return string.Join('\n', expected);
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Attempts cross-host insertion only while the expanded wrapper remains physically owned.</summary>
    /// <param name="siblingRelative">Whether to insert before the retained destination marker.</param>
    /// <returns>The insertion rejection and both hosts' callback and final ownership.</returns>
    private static (Exception? Error, bool PubliclyDetached, bool DuringOwnership, bool FinalOwnership,
        string OriginalText, string DestinationText, int Changes) CaptureExpandedShellMove(bool siblingRelative)
    {
        const double LayoutExtent = 300;
        const int ExpandedShellPublication = 4;
        var first = new Run("ab");
        var second = new Run("cd");
        var original = new TextBlock(first);
        original.Inlines.Add(second);
        var marker = new Run("keep");
        var destination = new TextBlock(marker);
        original.Measure(new(LayoutExtent, LayoutExtent));
        var range = new TextRange(first.ContentStart.GetPositionAtOffset(1)!, first.ContentEnd);
        int callbacks = 0;
        int changes = 0;
        bool detached = false;
        bool during = false;
        Exception? failure = null;
        range.Changed += (_, _) => changes++;
        var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler handler = (_, _) =>
        {
            callbacks++;
            if (callbacks != ExpandedShellPublication)
            {
                return;
            }

            detached = first.Parent is null;
            failure = TryMoveExpandedShell(destination, first, marker, siblingRelative);
            during = first.Parent is null && RetainsExpandedShellOwners(original, destination, first, marker);
        };
        descriptor.AddValueChanged(original, handler);
        try
        {
            range.Text = string.Empty;
        }
        finally
        {
            descriptor.RemoveValueChanged(original, handler);
        }

        bool final = RetainsExpandedShellOwners(original, destination, first, marker)
            && ReferenceEquals(first.Parent, original) && second.Parent is null;
        return (failure, detached, during, final, original.Text,
            new TextRange(destination.ContentStart, destination.ContentEnd).Text, changes);
    }

    /// <summary>Captures insertion rejection inside publication so the original edit can finish normally.</summary>
    /// <param name="destination">The second text host.</param>
    /// <param name="first">The physically owned run.</param>
    /// <param name="marker">The destination's retained original run.</param>
    /// <param name="siblingRelative">Whether to use sibling-relative insertion.</param>
    /// <returns>The insertion exception, or null if ownership was incorrectly accepted.</returns>
    private static Exception? TryMoveExpandedShell(TextBlock destination, Run first, Run marker, bool siblingRelative)
    {
        try
        {
            if (siblingRelative)
            {
                destination.Inlines.InsertBefore(marker, first);
            }
            else
            {
                destination.Inlines.Add(first);
            }

            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Checks both physical collections retain exactly their original owned elements.</summary>
    /// <param name="original">The editing text host.</param>
    /// <param name="destination">The second text host.</param>
    /// <param name="first">The original editing run.</param>
    /// <param name="marker">The destination's original run.</param>
    /// <returns>Whether both collection identities and destination ownership remain intact.</returns>
    private static bool RetainsExpandedShellOwners(TextBlock original, TextBlock destination, Run first, Run marker) =>
        original.Inlines.Count == 1 && ReferenceEquals(original.Inlines.FirstInline, first)
        && ReferenceEquals(original.Inlines.LastInline, first) && destination.Inlines.Count == 1
        && ReferenceEquals(destination.Inlines.FirstInline, marker) && ReferenceEquals(destination.Inlines.LastInline, marker)
        && ReferenceEquals(marker.Parent, destination);
#endif

    /// <summary>Gets the native callback oracle including interrupted merges and measured owner transfers.</summary>
    /// <param name="whole">Whether all first-run text was selected.</param>
    /// <param name="measured">Whether the host participated in layout.</param>
    /// <param name="throwAt">The failing callback number, or zero.</param>
    /// <returns>The exact native transcript.</returns>
    private static string ExpectedCallbacks(bool whole, bool measured, int throwAt) =>
        ((whole, measured, throwAt) switch
        {
            (false, false, 0) => TailSuccess,
            (true, false, 0) => WholeSuccess,
            (false, _, 1) => TailDeleteFailure,
            (true, _, 1) => WholeDeleteFailure,
            (false, false, DeletionPublication) => TailMergeFailure,
            (false, true, 0) => MeasuredTailSuccess,
            (true, true, 0) => MeasuredWholeSuccess,
            (false, true, DeletionPublication) => MeasuredTailDeleteFailure,
            (true, true, DeletionPublication) => MeasuredWholeDeleteFailure,
            (false, true, WrapperPublication) => MeasuredTailUnwrapFailure,
            (true, true, WrapperPublication) => MeasuredWholeDetachFailure,
            _ => throw new ArgumentOutOfRangeException(nameof(throwAt)),
        }).ReplaceLineEndings("\n");
}
