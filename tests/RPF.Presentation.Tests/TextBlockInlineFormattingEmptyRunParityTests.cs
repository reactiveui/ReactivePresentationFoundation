// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
#endif
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks whole-host replacement when two direct plain runs include empty content.</summary>
[NotInParallel]
public sealed partial class TextBlockInlineFormattingEmptyRunParityTests
{
    /// <summary>The first run callback label.</summary>
    private const string FirstSource = "first";

    /// <summary>The second run callback label.</summary>
    private const string SecondSource = "last";

    /// <summary>The host callback label.</summary>
    private const string BlockSource = "host";

    /// <summary>The range callback label.</summary>
    private const string RangeSource = "range";

    /// <summary>The absent public parent marker.</summary>
    private const string NullParent = "null";

    /// <summary>Parses only the fixed native case headers.</summary>
    private static readonly Regex HeaderPattern = new(
        @"first=\[(?<first>.*?)\] last=\[(?<second>.*?)\] measured=(?<measured>True|False) value=\[(?<value>.*?)\] throw=(?<failure>\d+): (?<state>.*)",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));
#if !RPF_NATIVE_ORACLE
    /// <summary>The previous measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;
#endif

    /// <summary>Gets fixed native success and interrupted callback observations.</summary>
    /// <returns>The two original texts, layout state, replacement, failure callback, and transcript.</returns>
    public static IEnumerable<(string First, string Second, bool Measured, string Value, int ThrowAt, string Expected)> Cases()
    {
        foreach (var block in NativeCases.Split(CaseMarker, StringSplitOptions.RemoveEmptyEntries))
        {
            var newline = block.IndexOf('\n');
            var header = HeaderPattern.Match(block[..newline]);
            var first = header.Groups["first"].Value;
            var second = header.Groups["second"].Value;
            var measured = bool.Parse(header.Groups["measured"].Value);
            var value = header.Groups["value"].Value.Replace("\\n", "\n", StringComparison.Ordinal);
            var failure = int.Parse(header.Groups["failure"].Value, CultureInfo.InvariantCulture);
            var expected = $"before: {header.Groups["state"].Value}\n{block[(newline + 1)..].TrimEnd()}";
            yield return (first, second, measured, value, failure, expected);
        }
    }

    /// <summary>Gets independent native endpoint and safe run-callback observations.</summary>
    /// <returns>The topology, selection, replacement, callback trigger, reentry action, and transcript.</returns>
    public static IEnumerable<(string Topology, string Selection, string Value, string Trigger, string Action, string Expected)> EndpointAndReentryCases()
    {
        foreach (var block in SpecialCases.Split(CaseMarker, StringSplitOptions.RemoveEmptyEntries))
        {
            var newline = block.IndexOf('\n');
            var parts = block[..newline].Split('/');
            yield return (parts[0], parts[1], parts[ValueColumn], parts[TriggerColumn], parts[ActionColumn], block[(newline + 1)..].TrimEnd());
        }
    }

    /// <summary>Gets distinct native collapsed trailing-empty caret failures and unmeasured no-ops.</summary>
    /// <returns>The layout state, replacement label, failure callback, and native transcript.</returns>
    public static IEnumerable<(bool Measured, string Value, int ThrowAt, string Expected)> CollapsedCaretCases()
    {
        foreach (var block in CaretCases.Split(CaseMarker, StringSplitOptions.RemoveEmptyEntries))
        {
            var newline = block.IndexOf('\n');
            var parts = block[..newline].Split('/');
            yield return (bool.Parse(parts[0]), parts[1], int.Parse(parts[CaretFailureColumn], CultureInfo.InvariantCulture), block[(newline + 1)..].TrimEnd());
        }
    }

    /// <summary>Gets native empty replacements interrupted by transferring one or both original runs.</summary>
    /// <returns>The topology, trigger, action, layout state, and exact native transcript.</returns>
    public static IEnumerable<(string Topology, string Trigger, string Action, bool Measured, string Expected)> EmptyReplacementMoveCases()
    {
        foreach (var block in MoveCases.Split(CaseMarker, StringSplitOptions.RemoveEmptyEntries))
        {
            var newline = block.IndexOf('\n');
            var parts = block[..newline].Split('/');
            yield return (parts[0], parts[1], parts[MoveActionColumn], bool.Parse(parts[MoveMeasuredColumn]), block[(newline + 1)..].TrimEnd());
        }
    }

    /// <summary>Gets native absent-root continuation and empty-span reselection observations.</summary>
    /// <returns>The topology, trigger, action, layout, span scope, and exact native transcript.</returns>
    public static IEnumerable<(string Topology, string Trigger, string Action, bool Measured, bool Scope, int ThrowAt, string Expected)> AbsentRootReentryCases()
    {
        foreach (var block in AbsentRootCases.Split(CaseMarker, StringSplitOptions.RemoveEmptyEntries))
        {
            var newline = block.IndexOf('\n');
            var parts = block[..newline].Split('/');
            yield return (
                parts[0],
                parts[1],
                parts[ReentryActionColumn],
                bool.Parse(parts[ReentryMeasuredColumn]),
                bool.Parse(parts[ReentryScopeColumn]),
                int.Parse(parts[ReentryFailureColumn], CultureInfo.InvariantCulture),
                block[(newline + 1)..].TrimEnd());
        }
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

    /// <summary>Preserves native empty wrapper ownership, callback order, live endpoints, and failure state.</summary>
    /// <param name="first">The first run's original text.</param>
    /// <param name="second">The second run's original text.</param>
    /// <param name="measured">Whether layout activates host publication.</param>
    /// <param name="value">The literal replacement.</param>
    /// <param name="throwAt">The failing callback, or zero.</param>
    /// <param name="expected">The fixed native transcript.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task EmptyDirectRunReplacementMatchesNative(string first, string second, bool measured, string value, int throwAt, string expected)
    {
        var actual = await OnSta(() => Capture(first, second, measured, value, throwAt));
        await Assert.That(actual).IsEqualTo(expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Null replacement rejects before publishing or changing empty wrappers and live endpoints.</summary>
    /// <param name="first">The first run's original text.</param>
    /// <param name="second">The second run's original text.</param>
    /// <param name="measured">Whether host layout has occurred.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", "cd", false)]
    [Arguments("", "cd", true)]
    [Arguments("ab", "", false)]
    [Arguments("ab", "", true)]
    [Arguments("", "", false)]
    [Arguments("", "", true)]
    public async Task NullReplacementMatchesNativeRejection(string first, string second, bool measured)
    {
        var actual = await OnSta(() => CaptureNullReplacement(first, second, measured));
        await Assert.That(actual.Error).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)actual.Error!).ParamName).IsEqualTo("textData");
        await Assert.That(actual.Changes).IsEqualTo(0);
        await Assert.That(actual.State).IsTrue();
        await Assert.That(actual.Identity).IsTrue();
    }

    /// <summary>Preserves endpoint construction and surviving native run-callback edits.</summary>
    /// <param name="topology">The empty-run topology.</param>
    /// <param name="selection">The endpoint construction.</param>
    /// <param name="value">The replacement label.</param>
    /// <param name="trigger">The reentrant callback source.</param>
    /// <param name="action">The nested edit or transfer.</param>
    /// <param name="expected">The fixed native transcript.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(EndpointAndReentryCases))]
    public async Task EndpointConstructionAndRunCallbackMatchNative(string topology, string selection, string value, string trigger, string action, string expected)
    {
        var actual = await OnSta(() => new SpecialObservation(topology, selection, trigger, action).Capture(value));
        await Assert.That(actual).IsEqualTo(expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Insertion at a trailing empty run preserves prior-run insertion and unwind notifications.</summary>
    /// <param name="measured">Whether layout activates host publication.</param>
    /// <param name="value">The replacement label.</param>
    /// <param name="throwAt">The failing callback, or zero.</param>
    /// <param name="expected">The fixed native callback transcript.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(CollapsedCaretCases))]
    public async Task CollapsedTrailingEmptyCaretFailureMatchesNative(bool measured, string value, int throwAt, string expected)
    {
        var actual = await OnSta(() => new SpecialObservation("last-empty", "run", NoAction, NoAction, measured, throwAt).Capture(value));
        await Assert.That(actual).IsEqualTo(expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Empty replacement resumes after callbacks transfer one or both original runs.</summary>
    /// <param name="topology">The initial empty-run topology.</param>
    /// <param name="trigger">The run deletion callback.</param>
    /// <param name="action">The run transfer action.</param>
    /// <param name="measured">Whether host layout activates publication.</param>
    /// <param name="expected">The native callback transcript.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(EmptyReplacementMoveCases))]
    public async Task EmptyReplacementRunTransferMatchesNative(string topology, string trigger, string action, bool measured, string expected)
    {
        var actual = await OnSta(() => new SpecialObservation(topology, BlockSource, trigger, action, measured).Capture("empty"));
        await Assert.That(actual).IsEqualTo(expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Nonempty replacement creates fresh physical content after callbacks remove original roots.</summary>
    /// <param name="topology">The original empty-run topology.</param>
    /// <param name="trigger">The run callback that removes the original roots.</param>
    /// <param name="action">The removal or reselection action.</param>
    /// <param name="measured">Whether layout activates host publication.</param>
    /// <param name="scope">Whether callback observations include the current span scope.</param>
    /// <param name="throwAt">The failing callback, or zero.</param>
    /// <param name="expected">The fixed native transcript.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(AbsentRootReentryCases))]
    public async Task AbsentRootContinuationAndSpanReselectionMatchNative(string topology, string trigger, string action, bool measured, bool scope, int throwAt, string expected)
    {
        var actual = await OnSta(() =>
        {
            var observation = new SpecialObservation(topology, BlockSource, trigger, action, measured, throwAt, scope);
            return (Trace: observation.Capture("X"), Graph: observation.InsertedGraph, Fresh: observation.HasNewRoot);
        });
        await Assert.That(actual.Trace).IsEqualTo(expected.ReplaceLineEndings("\n"));
        var prefix = action.EndsWith("span", StringComparison.Ordinal) ? "Span:|" : string.Empty;
        var text = throwAt == 0 ? "X" : string.Empty;
        await Assert.That(actual.Graph).IsEqualTo($"{prefix}Run:{text}");
        await Assert.That(actual.Fresh).IsTrue();
    }

    /// <summary>Describes the final physical inline collection.</summary>
    /// <param name="inlines">The physical children.</param>
    /// <returns>The native type and run-text labels.</returns>
    private static string DescribeChildren(InlineCollection inlines)
    {
        var children = new List<string>();
        foreach (Inline inline in inlines)
        {
            children.Add($"{inline.GetType().Name}:{(inline is Run run ? run.Text : string.Empty)}");
        }

        return string.Join(',', children);
    }

    /// <summary>Observes callback phases without enumerating native intermediate trees.</summary>
    /// <param name="firstText">The first run's initial content.</param>
    /// <param name="secondText">The second run's initial content.</param>
    /// <param name="measured">Whether host layout has occurred.</param>
    /// <param name="value">The replacement text.</param>
    /// <param name="throwAt">The callback that throws, or zero.</param>
    /// <returns>The exact callback and final-state transcript.</returns>
    private static string Capture(string firstText, string secondText, bool measured, string value, int throwAt)
    {
        var first = new Run(firstText);
        var second = new Run(secondText);
        var block = new TextBlock(first);
        block.Inlines.Add(second);
        Measure(block, measured);
        var root = block.ContentStart;
        var range = new TextRange(root, block.ContentEnd);
        var savedStart = range.Start;
        var savedEnd = range.End;
        var trace = new List<string>();
        var failure = new InvalidOperationException("handler failure");
        int count = 0;
        static string Parent(Run run) => run.Parent?.GetType().Name ?? NullParent;
        string State() => $"first={Escape(first.Text)}/{Parent(first)} last={Escape(second.Text)}/{Parent(second)} host={Escape(block.Text)} " +
            $"range={Escape(range.Text)}/{root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)}" +
            $"/{range.Start.LogicalDirection}/{range.End.LogicalDirection} " +
            $"saved={root.GetOffsetToPosition(savedStart)}/{root.GetOffsetToPosition(savedEnd)} " +
            $"identity={ReferenceEquals(savedStart, range.Start)}/{ReferenceEquals(savedEnd, range.End)}";
        void Record(string label)
        {
            count++;
            trace.Add($"{count} {label}: {State()}");
            if (count != throwAt)
            {
                return;
            }

            throw failure;
        }

        var runs = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        var blocks = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler firstChanged = (_, _) => Record(FirstSource);
        EventHandler secondChanged = (_, _) => Record(SecondSource);
        EventHandler blockChanged = (_, _) => Record(BlockSource);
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

    /// <summary>Captures native null validation without changing the text graph.</summary>
    /// <param name="firstText">The first run's initial content.</param>
    /// <param name="secondText">The second run's initial content.</param>
    /// <param name="measured">Whether to activate host publication.</param>
    /// <returns>The rejection, publication count, graph, and endpoint preservation.</returns>
    private static (Exception? Error, int Changes, bool State, bool Identity) CaptureNullReplacement(string firstText, string secondText, bool measured)
    {
        var first = new Run(firstText);
        var second = new Run(secondText);
        var block = new TextBlock(first);
        block.Inlines.Add(second);
        Measure(block, measured);
        var root = block.ContentStart;
        var range = new TextRange(root, block.ContentEnd);
        var start = range.Start;
        var end = range.End;
        string State() => $"{first.Text};{second.Text};{block.Text};{range.Text};" +
            $"{root.GetOffsetToPosition(range.Start)}/{root.GetOffsetToPosition(range.End)};{range.Start.LogicalDirection}/{range.End.LogicalDirection}";
        var before = State();
        int changes = 0;
        var runs = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        var blocks = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        EventHandler changed = (_, _) => changes++;
        runs.AddValueChanged(first, changed);
        runs.AddValueChanged(second, changed);
        blocks.AddValueChanged(block, changed);
        range.Changed += changed;
        Exception? error = null;
        try
        {
            range.Text = null!;
        }
        catch (Exception caught)
        {
            error = caught;
        }
        finally
        {
            runs.RemoveValueChanged(first, changed);
            runs.RemoveValueChanged(second, changed);
            blocks.RemoveValueChanged(block, changed);
            range.Changed -= changed;
        }

        bool graph = ReferenceEquals(block.Inlines.FirstInline, first) && ReferenceEquals(block.Inlines.LastInline, second)
            && ReferenceEquals(first.Parent, block) && ReferenceEquals(second.Parent, block);
        bool identity = ReferenceEquals(start, range.Start) && ReferenceEquals(end, range.End);
        return (error, changes, graph && before == State(), identity);
    }

    /// <summary>Records edit completion and the exact callback exception identity.</summary>
    /// <param name="range">The edited host range.</param>
    /// <param name="value">The replacement text.</param>
    /// <param name="trace">The callback transcript.</param>
    /// <param name="failure">The expected callback exception.</param>
    private static void ApplyReplacement(TextRange range, string value, List<string> trace, Exception failure)
    {
        try
        {
            range.Text = value;
            trace.Add("returned");
        }
        catch (Exception error)
        {
            trace.Add($"caught={error.GetType().Name}/{ReferenceEquals(error, failure)}");
        }
    }

    /// <summary>Activates host publication through layout.</summary>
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

    /// <summary>Escapes literal line endings in callback text.</summary>
    /// <param name="value">The observed text.</param>
    /// <returns>The unambiguous transcript representation.</returns>
    private static string Escape(string value) => value.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    /// <summary>Runs native WPF observations on an isolated STA thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The text mutation.</param>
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

    /// <summary>Captures isolated native endpoint and safe run-callback observations.</summary>
    private sealed class SpecialObservation
    {
        /// <summary>The original first run.</summary>
        private readonly Run _first;

        /// <summary>The original last run.</summary>
        private readonly Run _last;

        /// <summary>The original host.</summary>
        private readonly TextBlock _block = new();

        /// <summary>The transfer destination.</summary>
        private readonly TextBlock _other = new();

        /// <summary>The original host boundary.</summary>
        private readonly TextPointer _root;

        /// <summary>The observed selection.</summary>
        private readonly TextRange _range;

        /// <summary>The saved initial start.</summary>
        private readonly TextPointer _start;

        /// <summary>The saved initial end.</summary>
        private readonly TextPointer _end;

        /// <summary>The ordered callback observations.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The callback that performs the nested edit.</summary>
        private readonly string _trigger;

        /// <summary>The nested edit name.</summary>
        private readonly string _action;

        /// <summary>The failing callback number, or zero.</summary>
        private readonly int _throwAt;

        /// <summary>The expected publication exception.</summary>
        private readonly InvalidOperationException _failure = new("handler failure");

        /// <summary>Whether callback reentry selects a new span.</summary>
        private readonly bool _scope;

        /// <summary>The span added during scoped reentry.</summary>
        private Span? _span;

        /// <summary>Whether the nested edit has already started.</summary>
        private bool _did;

        /// <summary>The callback sequence number.</summary>
        private int _count;

        /// <summary>Initializes a new instance of the <see cref="SpecialObservation"/> class.</summary>
        /// <param name="topology">The empty-run layout.</param>
        /// <param name="selection">The original endpoint construction.</param>
        /// <param name="trigger">The nested edit callback.</param>
        /// <param name="action">The nested edit or transfer.</param>
        /// <param name="measured">Whether to activate host publication.</param>
        /// <param name="throwAt">The failing callback, or zero.</param>
        /// <param name="scope">Whether callback reentry selects an empty span.</param>
        public SpecialObservation(string topology, string selection, string trigger, string action, bool measured = true, int throwAt = 0, bool scope = false)
        {
            _first = new(topology == "last-empty" ? "ab" : string.Empty);
            _last = new(topology == "first-empty" ? "cd" : string.Empty);
            _block.Inlines.Add(_first);
            _block.Inlines.Add(_last);
            Measure(_block, measured);
            _root = _block.ContentStart;
            _range = selection switch
            {
                BlockSource => new(_root, _block.ContentEnd),
                "run" => new(_last.ContentStart, _last.ContentEnd),
                "elements" => new(_first.ElementStart, _last.ElementEnd),
                _ => throw new ArgumentException("Unknown native endpoint construction.", nameof(selection)),
            };
            _start = _range.Start;
            _end = _range.End;
            _trigger = trigger;
            _action = action;
            _throwAt = throwAt;
            _scope = scope;
        }

        /// <summary>Gets the final physical root and scoped child graph.</summary>
        public string InsertedGraph => _span is null ? DescribeChildren(_block.Inlines) : $"{DescribeChildren(_block.Inlines)}|{DescribeChildren(_span.Inlines)}";

        /// <summary>Gets a value indicating whether insertion created an original-host root.</summary>
        public bool HasNewRoot => !ReferenceEquals(_block.Inlines.FirstInline, _first) && !ReferenceEquals(_block.Inlines.FirstInline, _last);

        /// <summary>Subscribes original owners and records the outer edit.</summary>
        /// <param name="value">The replacement label.</param>
        /// <returns>The exact callback and final-state transcript.</returns>
        public string Capture(string value)
        {
            var runs = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
            var hosts = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler firstChanged = (_, _) => Changed(FirstSource);
            EventHandler lastChanged = (_, _) => Changed(SecondSource);
            EventHandler hostChanged = (_, _) => Changed(BlockSource);
            EventHandler rangeChanged = (_, _) => Changed(RangeSource);
            runs.AddValueChanged(_first, firstChanged);
            runs.AddValueChanged(_last, lastChanged);
            hosts.AddValueChanged(_block, hostChanged);
            _range.Changed += rangeChanged;
            _trace.Add($"before: {State()}");
            try
            {
                _range.Text = value == "empty" ? string.Empty : "X";
                _trace.Add("returned");
            }
            catch (Exception error)
            {
                _trace.Add($"caught={error.GetType().Name}/{(error is ArgumentException argument ? argument.ParamName : ReferenceEquals(error, _failure).ToString())}");
            }
            finally
            {
                runs.RemoveValueChanged(_first, firstChanged);
                runs.RemoveValueChanged(_last, lastChanged);
                hosts.RemoveValueChanged(_block, hostChanged);
                _range.Changed -= rangeChanged;
            }

            _trace.Add($"after: {State()}");
            if (_scope)
            {
                _trace.Add($"root children: {DescribeChildren(_block.Inlines)}");
                if (_span is not null)
                {
                    _trace.Add($"span children: {DescribeChildren(_span.Inlines)}");
                }
            }

            return string.Join('\n', _trace);
        }

        /// <summary>Gets the native public owner label.</summary>
        /// <param name="run">The original run.</param>
        /// <returns>The original, destination, or absent owner label.</returns>
        private string Owner(Run run)
        {
            if (ReferenceEquals(run.Parent, _block))
            {
                return "block";
            }

            return ReferenceEquals(run.Parent, _other) ? "other" : NullParent;
        }

        /// <summary>Observes original owners, physical selection, saved offsets, and reference identity.</summary>
        /// <returns>The exact native state.</returns>
        private string State() => $"first={Escape(_first.Text)}/{Owner(_first)} last={Escape(_last.Text)}/{Owner(_last)} " +
            $"host={Escape(_block.Text)} {Context()} range={Escape(_range.Text)}/{_root.GetOffsetToPosition(_range.Start)}/{_root.GetOffsetToPosition(_range.End)}/" +
            $"{_range.Start.LogicalDirection}/{_range.End.LogicalDirection} saved={_root.GetOffsetToPosition(_start)}/{_root.GetOffsetToPosition(_end)} " +
            $"identity={ReferenceEquals(_start, _range.Start)}/{ReferenceEquals(_end, _range.End)}";

        /// <summary>Records a callback and performs at most one nested edit.</summary>
        /// <param name="label">The original callback source.</param>
        private void Changed(string label)
        {
            _count++;
            _trace.Add($"{_count} {label}: {State()}");
            if (_count == _throwAt)
            {
                throw _failure;
            }

            if (_did || label != _trigger || _action == NoAction)
            {
                return;
            }

            _did = true;
            _trace.Add($"enter {_action}");
            Reenter();
            _trace.Add($"leave {_action}");
        }

        /// <summary>Performs only nested edits that survive in the isolated native process oracle.</summary>
        private void Reenter()
        {
            Action edit = _action switch
            {
                "setfirst" => () => _first.Text = "Q",
                "setlast" => () => _last.Text = "Q",
                "setrange" => () => _range.Text = "Q",
                "movefirst" => () => Move(_first),
                "movelast" => () => Move(_last),
                "moveboth" => MoveBoth,
                _ => StructuralAction(),
            };
            edit();
        }

        /// <summary>Selects the native structural continuation action.</summary>
        /// <returns>The requested root removal or span reselection.</returns>
        private Action StructuralAction() => _action switch
        {
            "dropboth" => DropBoth,
            "clear" => _block.Inlines.Clear,
            "clearselect" => ClearAndSelect,
            "remove" => RemoveForScope,
            "remove-span" => () => ReselectSpan(false),
            "clear-span" => () => ReselectSpan(true),
            _ => throw new InvalidOperationException("Unknown native reentry action."),
        };

        /// <summary>Removes both roots and records the empty physical scope.</summary>
        private void RemoveForScope()
        {
            DropBoth();
            _trace.Add($"removed: {State()}");
        }

        /// <summary>Gets the native scope or destination observation.</summary>
        /// <returns>The destination text or current span owner.</returns>
        private string Context()
        {
            if (!_scope)
            {
                return $"other={Escape(_other.Text)}";
            }

            if (_span is null)
            {
                return $"span={NoAction}";
            }

            return ReferenceEquals(_span.Parent, _block) ? "span=block" : "span=detached";
        }

        /// <summary>Removes both original roots in physical order.</summary>
        private void DropBoth()
        {
            _ = _block.Inlines.Remove(_first);
            _ = _block.Inlines.Remove(_last);
        }

        /// <summary>Clears the original roots and explicitly selects the empty host.</summary>
        private void ClearAndSelect()
        {
            _block.Inlines.Clear();
            _range.Select(_block.ContentStart, _block.ContentEnd);
        }

        /// <summary>Removes the original roots and selects a newly attached empty span.</summary>
        /// <param name="clear">Whether to clear the collection instead of removing each root.</param>
        private void ReselectSpan(bool clear)
        {
            if (clear)
            {
                _block.Inlines.Clear();
            }
            else
            {
                DropBoth();
            }

            _trace.Add($"removed: {State()}");
            _span = new();
            _block.Inlines.Add(_span);
            _trace.Add($"added span: {State()}");
            _range.Select(_span.ContentStart, _span.ContentEnd);
            _trace.Add($"selected span: {State()}");
        }

        /// <summary>Transfers both original run wrappers in the native callback order.</summary>
        private void MoveBoth()
        {
            Move(_first);
            Move(_last);
        }

        /// <summary>Transfers the original run into the second host during publication.</summary>
        /// <param name="run">The run to move.</param>
        private void Move(Run run)
        {
            _ = _block.Inlines.Remove(run);
            _other.Inlines.Add(run);
        }
    }
}
