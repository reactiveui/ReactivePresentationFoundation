// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
#endif
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks whole-host replacement of two plain direct runs against native WPF.</summary>
[NotInParallel]
public sealed class TextBlockWholeRunReplacementParityTests
{
    /// <summary>The native RetainedDeletionFailure transcript.</summary>
    private const string RetainedDeletionFailure = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 second:/TextBlock;/TextBlock;;
        caught:InvalidOperationException/True
        after:/TextBlock;/TextBlock;;
        3 host:/TextBlock;Z/TextBlock;Z;Z
        4 second:/TextBlock;Z/TextBlock;Z;Z
        5 second:/TextBlock;Z/TextBlock;Z;Z
        next returned
        final:/TextBlock;Z/TextBlock;Z;Z
        """;

    /// <summary>The native RetainedInsertionFailure transcript.</summary>
    private const string RetainedInsertionFailure = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 second:/TextBlock;/TextBlock;;
        3 host:/TextBlock;/TextBlock;;
        4 host:/TextBlock;/TextBlock;YZ;YZ
        5 second:/TextBlock;YZ/TextBlock;YZ;YZ
        caught:InvalidOperationException/True
        after:/TextBlock;YZ/TextBlock;YZ;YZ
        6 second:/TextBlock;/TextBlock;YZ;
        7 host:/TextBlock;/TextBlock;;
        8 host:/TextBlock;/TextBlock;Z;Z
        9 second:/TextBlock;Z/TextBlock;Z;Z
        10 second:/TextBlock;Z/TextBlock;Z;Z
        next returned
        final:/TextBlock;Z/TextBlock;Z;Z
        """;

    /// <summary>The native UnmeasuredRetainedDeletionFailure transcript.</summary>
    private const string UnmeasuredRetainedDeletionFailure = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 second:/TextBlock;/TextBlock;;
        caught:InvalidOperationException/True
        after:/TextBlock;/TextBlock;;
        3 second:/TextBlock;Z/TextBlock;;Z
        4 second:/TextBlock;Z/TextBlock;;Z
        next returned
        final:/TextBlock;Z/TextBlock;;Z
        """;

    /// <summary>The native UnmeasuredRetainedInsertionFailure transcript.</summary>
    private const string UnmeasuredRetainedInsertionFailure = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 second:/TextBlock;/TextBlock;;
        3 second:/TextBlock;YZ/TextBlock;;YZ
        caught:InvalidOperationException/True
        after:/TextBlock;YZ/TextBlock;;YZ
        4 second:/TextBlock;/TextBlock;;
        5 second:/TextBlock;Z/TextBlock;;Z
        6 second:/TextBlock;Z/TextBlock;;Z
        next returned
        final:/TextBlock;Z/TextBlock;;Z
        """;

    /// <summary>The native SameRunSuccess transcript.</summary>
    private const string SameRunSuccess = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 first:YZ/TextBlock;cd/TextBlock;;cd
        3 host:YZ/TextBlock;cd/TextBlock;cd;cd
        4 host:YZ/TextBlock;cd/TextBlock;Xcd;Xcd
        5 first:X/TextBlock;cd/TextBlock;Xcd;Xcd
        6 first:X/TextBlock;cd/TextBlock;Xcd;Xcd
        returned
        after:X/TextBlock;cd/TextBlock;Xcd;Xcd
        7 first:/TextBlock;cd/TextBlock;Xcd;cd
        8 host:/TextBlock;cd/TextBlock;cd;cd
        9 host:/TextBlock;cd/TextBlock;Zcd;Zcd
        10 first:Z/TextBlock;cd/TextBlock;Zcd;Zcd
        11 first:Z/TextBlock;cd/TextBlock;Zcd;Zcd
        next returned
        final:Z/TextBlock;cd/TextBlock;Zcd;Zcd
        """;

    /// <summary>The native SameRunFailure transcript.</summary>
    private const string SameRunFailure = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 first:YZ/TextBlock;cd/TextBlock;;cd
        caught:InvalidOperationException/True
        after:YZ/TextBlock;cd/TextBlock;;cd
        3 host:Z/TextBlock;cd/TextBlock;Zcd;Zcd
        4 first:Z/TextBlock;cd/TextBlock;Zcd;Zcd
        5 first:Z/TextBlock;cd/TextBlock;Zcd;Zcd
        next returned
        final:Z/TextBlock;cd/TextBlock;Zcd;Zcd
        """;

    /// <summary>The native UnmeasuredSameRunSuccess transcript.</summary>
    private const string UnmeasuredSameRunSuccess = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 first:YZ/TextBlock;cd/TextBlock;;cd
        3 first:X/TextBlock;cd/TextBlock;;Xcd
        4 first:X/TextBlock;cd/TextBlock;;Xcd
        returned
        after:X/TextBlock;cd/TextBlock;;Xcd
        5 first:/TextBlock;cd/TextBlock;;cd
        6 first:Z/TextBlock;cd/TextBlock;;Zcd
        7 first:Z/TextBlock;cd/TextBlock;;Zcd
        next returned
        final:Z/TextBlock;cd/TextBlock;;Zcd
        """;

    /// <summary>The native UnmeasuredSameRunFailure transcript.</summary>
    private const string UnmeasuredSameRunFailure = """
        1 first:/TextBlock;cd/TextBlock;;cd
        2 first:YZ/TextBlock;cd/TextBlock;;cd
        caught:InvalidOperationException/True
        after:YZ/TextBlock;cd/TextBlock;;cd
        3 first:Z/TextBlock;cd/TextBlock;;Zcd
        4 first:Z/TextBlock;cd/TextBlock;;Zcd
        next returned
        final:Z/TextBlock;cd/TextBlock;;Zcd
        """;

    /// <summary>The callback failure message.</summary>
    private const string HandlerFailure = "handler failure";

    /// <summary>The successful edit marker.</summary>
    private const string Returned = "returned";

    /// <summary>The absent public parent marker.</summary>
    private const string NullParent = "null";

    /// <summary>The first run notification label.</summary>
    private const string FirstSource = "first";

    /// <summary>The range notification label.</summary>
    private const string RangeSource = "range";

    /// <summary>The last measured callback.</summary>
    private const int MeasuredCallbacks = 8;

    /// <summary>The last unmeasured callback.</summary>
    private const int UnmeasuredCallbacks = 4;

    /// <summary>The measured host insertion callback.</summary>
    private const int HostInsertion = 6;

    /// <summary>The measured run insertion callback.</summary>
    private const int RunInsertion = 7;

    /// <summary>The unmeasured run insertion callback.</summary>
    private const int UnmeasuredInsertion = 3;

    /// <summary>The nested insertion callback.</summary>
    private const int NestedInsertion = 5;

    /// <summary>The extra unwind callback offset.</summary>
    private const int UnwindOffset = 2;

    /// <summary>The original second run state.</summary>
    private const string OriginalSecond = "cd/TextBlock";

    /// <summary>The cleared hosted run state.</summary>
    private const string EmptyRun = "/TextBlock";

    /// <summary>The detached empty run state.</summary>
    private const string DetachedRun = "/null";

    /// <summary>The host callback source.</summary>
    private const string Block = "block";

    /// <summary>The retained run callback source.</summary>
    private const string Second = "second";

    /// <summary>The cleared endpoint positions.</summary>
    private const string ClearedPositions = "1/1 saved=0/1";

#if !RPF_NATIVE_ORACLE
    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

#endif

    /// <summary>Gets successful and interrupted native replacement cases.</summary>
    /// <returns>The measurement, replacement, and failure combinations.</returns>
    public static IEnumerable<(bool Measured, string Value, int ThrowAt)> Cases()
    {
        foreach (bool measured in new[] { false, true })
        {
            foreach (string value in new[] { "X", string.Empty, "X\nY" })
            {
                yield return (measured, value, 0);
            }

            for (int phase = 1; phase <= (measured ? MeasuredCallbacks : UnmeasuredCallbacks); phase++)
            {
                yield return (measured, "X", phase);
            }
        }
    }

    /// <summary>Gets native nested edit interruptions and subsequent edits.</summary>
    /// <returns>The measured, same-run, failure, and native transcript cases.</returns>
    public static IEnumerable<(bool Measured, bool SameRun, int ThrowAt, string Expected)> ReentryCases()
    {
        yield return (true, false, UnwindOffset, RetainedDeletionFailure);
        yield return (true, false, NestedInsertion, RetainedInsertionFailure);
        yield return (false, false, UnwindOffset, UnmeasuredRetainedDeletionFailure);
        yield return (false, false, UnmeasuredInsertion, UnmeasuredRetainedInsertionFailure);
        yield return (true, true, 0, SameRunSuccess);
        yield return (true, true, UnwindOffset, SameRunFailure);
        yield return (false, true, 0, UnmeasuredSameRunSuccess);
        yield return (false, true, UnwindOffset, UnmeasuredSameRunFailure);
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Installs deterministic host measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>Preserves notification ordering, exception identity, ownership, and saved endpoints.</summary>
    /// <param name="measured">Whether layout activates text publication.</param>
    /// <param name="value">The literal replacement string.</param>
    /// <param name="throwAt">The failing callback, or zero.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task WholeHostReplacementMatchesNative(bool measured, string value, int throwAt)
    {
        var actual = await OnSta(() => Capture(measured, value, throwAt));
        await Assert.That(actual).IsEqualTo(Expected(measured, value, throwAt));
    }

    /// <summary>Reentrant edits to the retained run complete before outer deletion resumes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantRetainedRunEditMatchesNative()
    {
        var actual = await OnSta(static () => Capture(true, "X", 0, true));
        const string Expected = """
            before: first=ab/TextBlock second=cd/TextBlock host= range=abcd/1/7 saved=1/7 identity=True/True
            1 first: first=/TextBlock second=cd/TextBlock host= range=cd/1/5 saved=1/5 identity=True/True
            2 second: first=/TextBlock second=/TextBlock host= range=/1/3 saved=1/3 identity=True/True
            3 block: first=/TextBlock second=/TextBlock host= range=/1/3 saved=1/3 identity=True/True
            4 block: first=/TextBlock second=/TextBlock host=YZ range=YZ/1/5 saved=1/5 identity=True/True
            5 second: first=/TextBlock second=YZ/TextBlock host=YZ range=YZ/1/5 saved=1/5 identity=True/True
            6 second: first=/TextBlock second=YZ/TextBlock host=YZ range=YZ/1/5 saved=1/5 identity=True/True
            7 block: first=/TextBlock second=YZ/TextBlock host=YZ range=YZ/1/5 saved=1/5 identity=True/True
            8 block: first=/null second=YZ/TextBlock host=YZ range=YZ/1/3 saved=0/3 identity=False/False
            9 second: first=/null second=/TextBlock host=YZ range=/1/1 saved=0/1 identity=False/False
            10 block: first=/null second=/TextBlock host= range=/1/1 saved=0/1 identity=False/False
            11 block: first=/null second=/TextBlock host=X range=/1/1 saved=0/2 identity=False/False
            12 second: first=/null second=X/TextBlock host=X range=/1/1 saved=0/2 identity=False/False
            13 range: first=/null second=X/TextBlock host=X range=X/1/2 saved=0/2 identity=False/False
            returned
            after: first=/null second=X/TextBlock host=X range=X/1/2 saved=0/2 identity=False/False
            """;
        await Assert.That(actual).IsEqualTo(Expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Replacement selects literal text using native endpoint gravity.</summary>
    /// <param name="value">The replacement text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("X")]
    [Arguments("")]
    [Arguments("X\nY")]
    public async Task ReplacementEndpointGravityMatchesNative(string value)
    {
        var actual = await OnSta(() =>
        {
            var host = new TextBlock(new Run("ab"));
            host.Inlines.Add(new Run("cd"));
            var range = new TextRange(host.ContentStart, host.ContentEnd);
            range.Text = value;
            return (range.Start.LogicalDirection, range.End.LogicalDirection);
        });
        await Assert.That(actual.Item1).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(actual.Item2).IsEqualTo(value.Length == 0 ? LogicalDirection.Backward : LogicalDirection.Forward);
    }

    /// <summary>Throwing before observing endpoints preserves the original normalized selection.</summary>
    /// <param name="measured">Whether layout activates host publication.</param>
    /// <param name="saved">Whether endpoints were saved before replacement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ThrowBeforeReadingEndpointsMatchesNative(bool measured, bool saved)
    {
        var actual = await OnSta(() => CaptureUnreadFailure(measured, saved));
        await Assert.That(actual.State).IsEqualTo("/TextBlock;cd/TextBlock;;cd;1/5;Backward/Forward;0;True");
        await Assert.That(actual.StartIdentity).IsEqualTo(saved);
        await Assert.That(actual.EndIdentity).IsEqualTo(saved);
    }

    /// <summary>Nested callback failures preserve recovery edits and same-run typed continuation.</summary>
    /// <param name="measured">Whether host publication is active.</param>
    /// <param name="sameRun">Whether the callback edits its own run.</param>
    /// <param name="throwAt">The callback that throws, or zero.</param>
    /// <param name="expected">The fixed native transcript.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ReentryCases))]
    public async Task ReentrantFailureAndSubsequentEditMatchNative(bool measured, bool sameRun, int throwAt, string expected)
    {
        var actual = await OnSta(() => CaptureFollowup(measured, sameRun, throwAt));
        await Assert.That(actual).IsEqualTo(expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Existing selections retain live empty boundaries while fresh ranges normalize current content.</summary>
    /// <param name="wholeHost">Whether to edit the whole range instead of the first run.</param>
    /// <param name="nested">Whether the first callback deletes the retained run before throwing.</param>
    /// <param name="throwing">Whether the callback interrupts replacement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, false, true)]
    [Arguments(true, true, true)]
    public async Task ExistingAndFreshRangesKeepDistinctNativeBoundaries(bool wholeHost, bool nested, bool throwing)
    {
        var actual = await OnSta(() => CaptureFreshRangeDistinction(wholeHost, nested, throwing));
        var expected = nested
            ? "/1/3/Backward/Forward;/1/1/Backward/Backward;True/True"
            : "cd/1/5/Backward/Forward;cd/3/5/Backward/Forward;True/True";
        await Assert.That(actual.State).IsEqualTo(expected);
        await Assert.That(actual.Failure).IsEqualTo(throwing);
    }

    /// <summary>Unchanged coerced values suppress run notifications while physical range edits publish host text.</summary>
    /// <param name="binding">Whether to exercise one-way source updates instead of a physical edit.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstantCoercionPreservesNativeNotificationSuppression(bool binding)
    {
        var actual = await OnSta(() => CaptureConstantCoercion(binding));
        var expected = binding
            ? "before:Z/Z/Z\nafter:Z/Z/Z\nbound=True"
            : "before:Z/Z/Z\nblock:Z//\nblock:Z/X/X\nafter:Z/X/X\nbound=False";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Builds the fixed .NET 10 and .NET 11 native callback phases.</summary>
    /// <param name="measured">Whether host publication is active.</param>
    /// <param name="value">The replacement text.</param>
    /// <param name="throwAt">The failing callback number.</param>
    /// <returns>The exact expected transcript.</returns>
    private static string Expected(bool measured, string value, int throwAt)
    {
        var escaped = Escape(value);
        var end = value.Length + 1;
        static string State(string first, string second, string host, string text, string positions, bool identity = false) =>
            $"first={first} second={second} host={host} range={text}/{positions} identity={identity}/{identity}";
        var initial = State("ab/TextBlock", OriginalSecond, string.Empty, "abcd", "1/7 saved=1/7", true);
        var deletion = State(EmptyRun, OriginalSecond, string.Empty, "cd", "1/5 saved=1/5", true);
        var publishedDeletion = State(EmptyRun, OriginalSecond, "cd", "cd", "1/5 saved=1/5", true);
        var detached = State(DetachedRun, OriginalSecond, "cd", "cd", "1/3 saved=0/3");
        var cleared = State(DetachedRun, EmptyRun, measured ? "cd" : string.Empty, string.Empty, ClearedPositions);
        var empty = State(DetachedRun, EmptyRun, string.Empty, string.Empty, ClearedPositions);
        var publication = State(DetachedRun, EmptyRun, escaped, string.Empty, $"1/1 saved=0/{end}");
        var insertion = State(DetachedRun, $"{escaped}/TextBlock", measured ? escaped : string.Empty, string.Empty, $"1/1 saved=0/{end}");
        var selected = State(DetachedRun, $"{escaped}/TextBlock", measured ? escaped : string.Empty, escaped, $"1/{end} saved=0/{end}");
        var phases = new List<(string Source, string State)> { (FirstSource, deletion) };
        if (measured)
        {
            phases.Add((Block, publishedDeletion));
            phases.Add((Block, detached));
        }

        phases.Add((Second, cleared));
        if (measured)
        {
            phases.Add((Block, empty));
        }

        if (value.Length != 0)
        {
            if (measured)
            {
                phases.Add((Block, publication));
            }

            phases.Add((Second, insertion));
        }

        phases.Add((RangeSource, selected));
        return ExpectedTrace(measured, throwAt, initial, phases);
    }

    /// <summary>Applies fixed callback failure boundaries to the native phases.</summary>
    /// <param name="measured">Whether host publication is active.</param>
    /// <param name="throwAt">The failing callback.</param>
    /// <param name="initial">The initial state.</param>
    /// <param name="phases">The native successful phases.</param>
    /// <returns>The interrupted transcript.</returns>
    private static string ExpectedTrace(bool measured, int throwAt, string initial, List<(string Source, string State)> phases)
    {
        var trace = new List<string> { $"before: {initial}" };
        var final = initial;
        for (int index = 0; index < phases.Count; index++)
        {
            final = phases[index].State;
            trace.Add($"{index + 1} {phases[index].Source}: {final}");
            if (index + 1 == throwAt)
            {
                if ((measured && throwAt is HostInsertion or RunInsertion) || (!measured && throwAt == UnmeasuredInsertion))
                {
                    trace.Add($"{index + UnwindOffset} range: {final}");
                }

                trace.Add("caught InvalidOperationException/True");
                trace.Add($"after: {final}");
                return string.Join('\n', trace);
            }
        }

        trace.Add(Returned);
        trace.Add($"after: {final}");
        return string.Join('\n', trace);
    }

    /// <summary>Captures callbacks without enumerating an intermediate native text tree.</summary>
    /// <param name="measured">Whether the host participates in layout.</param>
    /// <param name="value">The replacement text.</param>
    /// <param name="throwAt">The failing callback number.</param>
    /// <param name="reenter">Whether to edit the retained run from the first callback.</param>
    /// <returns>The observed transcript.</returns>
    private static string Capture(bool measured, string value, int throwAt, bool reenter = false)
    {
        var block = new TextBlock();
        var first = new Run("ab");
        var second = new Run("cd");
        block.Inlines.Add(first);
        block.Inlines.Add(second);
        Measure(block, measured);

        var root = block.ContentStart;
        var range = new TextRange(root, block.ContentEnd);
        var savedStart = range.Start;
        var savedEnd = range.End;
        var trace = new List<string>();
        var failure = new InvalidOperationException(HandlerFailure);
        int count = 0;
        static string Parent(Run run) => run.Parent?.GetType().Name ?? NullParent;
        string State() => $"first={Escape(first.Text)}/{Parent(first)} second={Escape(second.Text)}/{Parent(second)} host={Escape(block.Text)} " +
            $"range={Escape(range.Text)}/{root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)} " +
            $"saved={root.GetOffsetToPosition(savedStart)}/{root.GetOffsetToPosition(savedEnd)} " +
            $"identity={ReferenceEquals(savedStart, range.Start)}/{ReferenceEquals(savedEnd, range.End)}";
        void Record(string source)
        {
            count++;
            trace.Add($"{count} {source}: {State()}");
            if (reenter && count == 1)
            {
                second.Text = "YZ";
            }

            if (count != throwAt)
            {
                return;
            }

            throw failure;
        }

        var runs = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        var blocks = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler firstChanged = (_, _) => Record(FirstSource);
        EventHandler secondChanged = (_, _) => Record(Second);
        EventHandler blockChanged = (_, _) => Record(Block);
        EventHandler rangeChanged = (_, _) => Record(RangeSource);
        runs.AddValueChanged(first, firstChanged);
        runs.AddValueChanged(second, secondChanged);
        blocks.AddValueChanged(block, blockChanged);
        range.Changed += rangeChanged;
        trace.Add($"before: {State()}");
        try
        {
            ApplyReplacement(range, value, trace, failure);
        }
        finally
        {
            runs.RemoveValueChanged(first, firstChanged);
            runs.RemoveValueChanged(second, secondChanged);
            blocks.RemoveValueChanged(block, blockChanged);
            range.Changed -= rangeChanged;
        }

        trace.Add($"after: {State()}");
        return string.Join('\n', trace);
    }

    /// <summary>Throws directly from deletion publication without consulting the active range.</summary>
    /// <param name="measured">Whether the host participates in layout.</param>
    /// <param name="saved">Whether to retain the original normalized endpoints.</param>
    /// <returns>The final graph, range, exception, and endpoint identities.</returns>
    private static (string State, bool StartIdentity, bool EndIdentity) CaptureUnreadFailure(bool measured, bool saved)
    {
        var first = new Run("ab");
        var second = new Run("cd");
        var block = new TextBlock(first);
        block.Inlines.Add(second);
        Measure(block, measured);
        var root = block.ContentStart;
        var range = new TextRange(root, block.ContentEnd);
        var oldStart = saved ? range.Start : null;
        var oldEnd = saved ? range.End : null;
        int changes = 0;
        range.Changed += (_, _) => changes++;
        var failure = new InvalidOperationException(HandlerFailure);
        var descriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        EventHandler handler = (_, _) => throw failure;
        descriptor.AddValueChanged(first, handler);
        bool sameFailure = false;
        try
        {
            range.Text = "X";
        }
        catch (Exception error)
        {
            sameFailure = ReferenceEquals(error, failure);
        }
        finally
        {
            descriptor.RemoveValueChanged(first, handler);
        }

        var start = range.Start;
        var end = range.End;
        var state = $"{first.Text}/{first.Parent?.GetType().Name};{second.Text}/{second.Parent?.GetType().Name};{block.Text};{range.Text};" +
            $"{root.GetOffsetToPosition(start)}/{root.GetOffsetToPosition(end)};{start.LogicalDirection}/{end.LogicalDirection};{changes};{sameFailure}";
        return (state, ReferenceEquals(oldStart, start), ReferenceEquals(oldEnd, end));
    }

    /// <summary>Observes nested typed assignments, interruption, and a subsequent independent edit.</summary>
    /// <param name="measured">Whether to activate host publication.</param>
    /// <param name="sameRun">Whether the first run callback edits itself.</param>
    /// <param name="throwAt">The failing callback, or zero.</param>
    /// <returns>The ordered native callback and recovery transcript.</returns>
    private static string CaptureFollowup(bool measured, bool sameRun, int throwAt)
    {
        var first = new Run("ab");
        var second = new Run("cd");
        var block = new TextBlock(first);
        block.Inlines.Add(second);
        Measure(block, measured);
        var range = new TextRange(block.ContentStart, block.ContentEnd);
        var trace = new List<string>();
        var failure = new InvalidOperationException(HandlerFailure);
        bool reentered = false;
        int count = 0;
        string State() => $"{first.Text}/{first.Parent?.GetType().Name ?? NullParent};{second.Text}/{second.Parent?.GetType().Name ?? NullParent};{block.Text};{range.Text}";
        void Record(string label)
        {
            count++;
            trace.Add($"{count} {label}:{State()}");
            if (count != throwAt)
            {
                return;
            }

            throw failure;
        }

        var runs = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        var blocks = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler firstChanged = (_, _) =>
        {
            Record(FirstSource);
            if (reentered)
            {
                return;
            }

            reentered = true;
            (sameRun ? first : second).Text = "YZ";
        };
        EventHandler secondChanged = (_, _) => Record(Second);
        EventHandler blockChanged = (_, _) => Record("host");
        EventHandler rangeChanged = (_, _) => Record(RangeSource);
        runs.AddValueChanged(first, firstChanged);
        runs.AddValueChanged(second, secondChanged);
        blocks.AddValueChanged(block, blockChanged);
        range.Changed += rangeChanged;
        try
        {
            ApplyFollowupEdit(() => ReplaceOuter(first, range, sameRun), trace, failure, string.Empty);
            trace.Add($"after:{State()}");
            ApplyFollowupEdit(() => (sameRun ? first : second).Text = "Z", trace, failure, "next ");
            trace.Add($"final:{State()}");
        }
        finally
        {
            runs.RemoveValueChanged(first, firstChanged);
            runs.RemoveValueChanged(second, secondChanged);
            blocks.RemoveValueChanged(block, blockChanged);
            range.Changed -= rangeChanged;
        }

        return string.Join('\n', trace);
    }

    /// <summary>Selects ordinary typed replacement or whole-host replacement.</summary>
    /// <param name="first">The first run.</param>
    /// <param name="range">The host range.</param>
    /// <param name="sameRun">Whether to exercise same-run typed continuation.</param>
    private static void ReplaceOuter(Run first, TextRange range, bool sameRun)
    {
        if (sameRun)
        {
            first.Text = "X";
            return;
        }

        range.Text = "X";
    }

    /// <summary>Records completion or exact exception identity for an independently attempted edit.</summary>
    /// <param name="edit">The text mutation.</param>
    /// <param name="trace">The callback transcript.</param>
    /// <param name="failure">The expected callback exception.</param>
    /// <param name="prefix">The subsequent edit prefix, or empty.</param>
    private static void ApplyFollowupEdit(Action edit, List<string> trace, Exception failure, string prefix)
    {
        try
        {
            edit();
            trace.Add(prefix + Returned);
        }
        catch (Exception error)
        {
            trace.Add($"{prefix}caught:{error.GetType().Name}/{ReferenceEquals(error, failure)}");
        }
    }

    /// <summary>Compares surviving live boundaries with a newly normalized host range.</summary>
    /// <param name="wholeHost">Whether to replace the host range.</param>
    /// <param name="nested">Whether the callback edits the retained second run.</param>
    /// <param name="throwing">Whether callback publication throws.</param>
    /// <returns>The old and fresh selections, identity, and exception comparison.</returns>
    private static (string State, bool Failure) CaptureFreshRangeDistinction(bool wholeHost, bool nested, bool throwing)
    {
        var first = new Run("ab");
        var second = new Run("cd");
        var block = new TextBlock(first);
        block.Inlines.Add(second);
        Measure(block, true);
        var root = block.ContentStart;
        var range = new TextRange(root, block.ContentEnd);
        var savedStart = range.Start;
        var savedEnd = range.End;
        var failure = new InvalidOperationException(HandlerFailure);
        var descriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        EventHandler firstChanged = (_, _) =>
        {
            if (nested)
            {
                second.Text = "YZ";
                return;
            }

            if (!throwing)
            {
                return;
            }

            throw failure;
        };
        EventHandler secondChanged = (_, _) => throw failure;
        descriptor.AddValueChanged(first, firstChanged);
        descriptor.AddValueChanged(second, secondChanged);
        bool sameFailure = false;
        try
        {
            if (wholeHost)
            {
                range.Text = "X";
            }
            else
            {
                first.Text = throwing ? "X" : string.Empty;
            }
        }
        catch (Exception error)
        {
            sameFailure = ReferenceEquals(error, failure);
        }
        finally
        {
            descriptor.RemoveValueChanged(first, firstChanged);
            descriptor.RemoveValueChanged(second, secondChanged);
        }

        var fresh = new TextRange(block.ContentStart, block.ContentEnd);
        var state = $"{ObserveSelection(root, range)};{ObserveSelection(root, fresh)};" +
            $"{ReferenceEquals(savedStart, range.Start)}/{ReferenceEquals(savedEnd, range.End)}";
        return (state, sameFailure);
    }

    /// <summary>Observes selected text, symbol bounds, and endpoint gravity.</summary>
    /// <param name="root">The host's original boundary.</param>
    /// <param name="range">The observed selection.</param>
    /// <returns>The exact native selection state.</returns>
    private static string ObserveSelection(TextPointer root, TextRange range) =>
        $"{range.Text}/{root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)}/{range.Start.LogicalDirection}/{range.End.LogicalDirection}";

    /// <summary>Observes physical text independently of an unchanged effective coerced value.</summary>
    /// <param name="binding">Whether to update a bound source instead of the physical range.</param>
    /// <returns>The exact host and run notification transcript.</returns>
    private static string CaptureConstantCoercion(bool binding)
    {
        var run = new ConstantCoercionRun { Text = "ab" };
        var block = new TextBlock(run);
        Measure(block, true);
        run.Fixed = true;
        run.CoerceValue(Run.TextProperty);
        var source = new CoercionSource();
        if (binding)
        {
            _ = BindingOperations.SetBinding(run, Run.TextProperty, new Binding(nameof(CoercionSource.Value))
            {
                Source = source,
                Mode = BindingMode.OneWay,
            });
        }

        var trace = new List<string>();
        string State() => $"{run.Text}/{new TextRange(run.ContentStart, run.ContentEnd).Text}/{block.Text}";
        var runs = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(ConstantCoercionRun));
        var blocks = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler runChanged = (_, _) => trace.Add($"run:{State()}");
        EventHandler blockChanged = (_, _) => trace.Add($"block:{State()}");
        runs.AddValueChanged(run, runChanged);
        blocks.AddValueChanged(block, blockChanged);
        trace.Add($"before:{State()}");
        try
        {
            if (binding)
            {
                source.Value = "other";
            }
            else
            {
                new TextRange(run.ContentStart, run.ContentEnd).Text = "X";
                run.Text = "other";
            }
        }
        finally
        {
            runs.RemoveValueChanged(run, runChanged);
            blocks.RemoveValueChanged(block, blockChanged);
        }

        trace.Add($"after:{State()}");
        trace.Add($"bound={BindingOperations.IsDataBound(run, Run.TextProperty)}");
        return string.Join('\n', trace);
    }

    /// <summary>Records replacement success or the callback exception identity.</summary>
    /// <param name="range">The edited range.</param>
    /// <param name="value">The replacement string.</param>
    /// <param name="trace">The callback transcript.</param>
    /// <param name="failure">The expected callback exception.</param>
    private static void ApplyReplacement(TextRange range, string value, List<string> trace, Exception failure)
    {
        try
        {
            range.Text = value;
            trace.Add(Returned);
        }
        catch (Exception error)
        {
            trace.Add($"caught {error.GetType().Name}/{ReferenceEquals(error, failure)}");
        }
    }

    /// <summary>Activates native host text publication through layout.</summary>
    /// <param name="block">The text host.</param>
    /// <param name="measured">Whether layout is requested.</param>
    private static void Measure(TextBlock block, bool measured)
    {
        const double LayoutExtent = 300;
        if (!measured)
        {
            return;
        }

        block.Measure(new(LayoutExtent, LayoutExtent));
        block.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
    }

    /// <summary>Escapes literal line endings for unambiguous native transcripts.</summary>
    /// <param name="value">The observed text.</param>
    /// <returns>The escaped text.</returns>
    private static string Escape(string value) => value.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    /// <summary>Runs native WPF observations on their own STA thread.</summary>
    /// <typeparam name="T">The observed result type.</typeparam>
    /// <param name="action">The native operation.</param>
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

    /// <summary>Coerces text to a fixed effective value after initial native setup.</summary>
    private sealed class ConstantCoercionRun : Run
    {
        /// <summary>Installs coercion while retaining native run property callbacks.</summary>
        static ConstantCoercionRun() => TextProperty.OverrideMetadata(
            typeof(ConstantCoercionRun),
            new FrameworkPropertyMetadata(string.Empty, null, static (owner, value) => ((ConstantCoercionRun)owner).Fixed ? "Z" : value));

        /// <summary>Gets or sets whether text is coerced to the fixed value.</summary>
        public bool Fixed { get; set; }
    }

    /// <summary>Publishes one-way binding source changes.</summary>
    private sealed class CoercionSource : INotifyPropertyChanged
    {
        /// <summary>Occurs after the source value changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the text binding source value.</summary>
        public string Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = "source";
    }
}
