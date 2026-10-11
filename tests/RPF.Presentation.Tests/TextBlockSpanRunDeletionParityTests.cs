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

/// <summary>Checks native whole-first-run deletion inside a plain root span with two plain runs.</summary>
/// <remarks>
/// The oracle was captured from native WPF on .NET 10 and .NET 11 on 2026-10-28.
/// Descriptor subscriptions intentionally materialize both original run text values.
/// This cohort excludes suffix deletion, span extraction, formatted elements, and callback edits.
/// </remarks>
[NotInParallel]
public sealed class TextBlockSpanRunDeletionParityTests
{
    /// <summary>The native symbol anchors before deleting the first run's text.</summary>
    private const string InitialAnchors = "0/TextBlock|0/TextBlock|1/Span|1/Span|2/first|2/first|3/first|3/first|4/first|4/first|" +
        "5/Span|5/Span|6/second|6/second|7/second|7/second|8/second|8/second|9/Span|9/Span|10/TextBlock|10/TextBlock";

    /// <summary>The native symbol anchors after text deletion, before removing its empty wrapper.</summary>
    private const string DeletedAnchors = "0/TextBlock|0/TextBlock|1/Span|1/Span|2/first|2/first|2/first|2/first|2/first|2/first|" +
        "3/Span|3/Span|4/second|4/second|5/second|5/second|6/second|6/second|7/Span|7/Span|8/TextBlock|8/TextBlock";

    /// <summary>The native symbol anchors after removing the first run's empty wrapper.</summary>
    private const string DetachedAnchors = "0/TextBlock|0/TextBlock|1/Span|1/Span|1/Span|1/Span|1/Span|1/Span|1/Span|1/Span|" +
        "1/Span|1/Span|2/second|2/second|3/second|3/second|4/second|4/second|5/Span|5/Span|6/TextBlock|6/TextBlock";

    /// <summary>The native callback source and first-run owner label.</summary>
    private const string First = "first";

    /// <summary>The native host callback label.</summary>
    private const string Block = "block";

    /// <summary>The native range callback label.</summary>
    private const string Range = "range";

#if !RPF_NATIVE_ORACLE
    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Provides deterministic text measurement for host publication.</summary>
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

    /// <summary>Preserves native callback order, failure state, original ownership, and live pointers.</summary>
    /// <param name="measured">Whether layout activates host text publication.</param>
    /// <param name="throwAt">The callback number that throws, or zero for success.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(false, 1)]
    [Arguments(false, 2)]
    [Arguments(true, 0)]
    [Arguments(true, 1)]
    [Arguments(true, 2)]
    [Arguments(true, 3)]
    [Arguments(true, 4)]
    public async Task WholeFirstRunDeletionMatchesNativeState(bool measured, int throwAt)
    {
        var actual = await OnSta(() => new Observation(measured).Capture(throwAt));
        await Assert.That(actual).IsEqualTo(ExpectedTranscript(measured, throwAt));
    }

    /// <summary>Gets the fixed native states, including each committed failure boundary.</summary>
    /// <param name="measured">Whether host publication is active.</param>
    /// <param name="throwAt">The failing callback number, or zero.</param>
    /// <returns>The exact native callback and final transcript.</returns>
    private static string ExpectedTranscript(bool measured, int throwAt)
    {
        const string Before = "first=ab/Span second=cd/Span span=TextBlock host= range=ab/2/4 saved=2/4 identity=True/True " +
            $"gravity=Backward/Forward anchors={InitialAnchors} anchorGravityPreserved=True";
        const string Deleted = "first=/Span second=cd/Span span=TextBlock host= range=/2/2 saved=2/2 identity=True/False " +
            $"gravity=Backward/Backward anchors={DeletedAnchors} anchorGravityPreserved=True";
        const string Detached = "first=/null second=cd/Span span=TextBlock host= range=/2/2 saved=1/1 identity=False/False " +
            $"gravity=Backward/Backward anchors={DetachedAnchors} anchorGravityPreserved=True";
        string publishedDeletion = Deleted.Replace("host= ", "host=cd ", StringComparison.Ordinal);
        string publishedDetachment = Detached.Replace("host= ", "host=cd ", StringComparison.Ordinal);
        (string Source, string State)[] events = measured
            ? [(First, Deleted), (Block, publishedDeletion), (Block, publishedDetachment), (Range, publishedDetachment)]
            : [(First, Deleted), (Range, Detached)];
        int count = throwAt == 0 ? events.Length : throwAt;
        var trace = new List<string> { $"before: {Before}" };
        for (int index = 0; index < count; index++)
        {
            trace.Add($"{index + 1} {events[index].Source}: {events[index].State}");
        }

        trace.Add(throwAt == 0 ? "returned" : "caught InvalidOperationException/True");
        trace.Add($"after: {events[count - 1].State}");
        if (throwAt == 0)
        {
            trace.Add("retainedGraph=True caretAtSecond=True/True");
        }

        return string.Join('\n', trace);
    }

    /// <summary>Runs native document operations on an isolated STA.</summary>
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

    /// <summary>Owns one isolated native observation and its retained original document references.</summary>
    private sealed class Observation
    {
        /// <summary>The original host.</summary>
        private readonly TextBlock _block = new();

        /// <summary>The first original run.</summary>
        private readonly Run _first = new("ab");

        /// <summary>The second original run.</summary>
        private readonly Run _second = new("cd");

        /// <summary>The original root span.</summary>
        private readonly Span _span = new();

        /// <summary>The original host boundary.</summary>
        private readonly TextPointer _root;

        /// <summary>The edited range.</summary>
        private readonly TextRange _range;

        /// <summary>The original range start.</summary>
        private readonly TextPointer _savedStart;

        /// <summary>The original range end.</summary>
        private readonly TextPointer _savedEnd;

        /// <summary>The independently retained original symbol anchors.</summary>
        private readonly List<TextPointer> _anchors;

        /// <summary>Initializes a new instance of the <see cref="Observation"/> class.</summary>
        /// <param name="measured">Whether to activate host publication with layout.</param>
        public Observation(bool measured)
        {
            const double LayoutExtent = 300;
            _span.Inlines.Add(_first);
            _span.Inlines.Add(_second);
            _block.Inlines.Add(_span);
            if (measured)
            {
                _block.Measure(new(LayoutExtent, LayoutExtent));
            }

            _root = _block.ContentStart;
            _range = new(_first.ContentStart, _first.ContentEnd);
            _savedStart = _range.Start;
            _savedEnd = _range.End;
            _anchors = CreateAnchors(_block);
        }

        /// <summary>Observes all publications and the exact injected exception instance.</summary>
        /// <param name="throwAt">The failing callback number, or zero.</param>
        /// <returns>The callback and final-state transcript.</returns>
        public string Capture(int throwAt)
        {
            var trace = new List<string>();
            var failure = new InvalidOperationException("handler failure");
            int callbacks = 0;
            void Record(string source)
            {
                callbacks++;
                trace.Add($"{callbacks} {source}: {State()}");
                if (callbacks != throwAt)
                {
                    return;
                }

                throw failure;
            }

            var runDescriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
            var blockDescriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
            EventHandler firstChanged = (_, _) => Record(First);
            EventHandler secondChanged = (_, _) => Record("second");
            EventHandler blockChanged = (_, _) => Record(Block);
            EventHandler rangeChanged = (_, _) => Record(Range);
            runDescriptor.AddValueChanged(_first, firstChanged);
            runDescriptor.AddValueChanged(_second, secondChanged);
            blockDescriptor.AddValueChanged(_block, blockChanged);
            _range.Changed += rangeChanged;
            trace.Add($"before: {State()}");
            try
            {
                _range.Text = string.Empty;
                trace.Add("returned");
            }
            catch (Exception error)
            {
                trace.Add($"caught {error.GetType().Name}/{ReferenceEquals(error, failure)}");
            }
            finally
            {
                runDescriptor.RemoveValueChanged(_first, firstChanged);
                runDescriptor.RemoveValueChanged(_second, secondChanged);
                blockDescriptor.RemoveValueChanged(_block, blockChanged);
                _range.Changed -= rangeChanged;
            }

            trace.Add($"after: {State()}");
            if (throwAt == 0)
            {
                trace.Add(SuccessfulGraph());
            }

            return string.Join('\n', trace);
        }

        /// <summary>Captures independent original pointers at every symbol in both directions.</summary>
        /// <param name="block">The original text host.</param>
        /// <returns>The live pointers ordered by offset and gravity.</returns>
        private static List<TextPointer> CreateAnchors(TextBlock block)
        {
            var root = block.ContentStart;
            int extent = root.GetOffsetToPosition(block.ContentEnd);
            var anchors = new List<TextPointer>();
            for (int offset = 0; offset <= extent; offset++)
            {
                anchors.Add(root.GetPositionAtOffset(offset, LogicalDirection.Backward)!);
                anchors.Add(root.GetPositionAtOffset(offset, LogicalDirection.Forward)!);
            }

            return anchors;
        }

        /// <summary>Observes callback state using original references rather than collection traversal.</summary>
        /// <returns>The exact owner, cached text, endpoint, and anchor state.</returns>
        private string State() => $"first={_first.Text}/{Parent(_first.Parent)} second={_second.Text}/{Parent(_second.Parent)} " +
            $"span={Parent(_span.Parent)} host={_block.Text} range={_range.Text}/{_root.GetOffsetToPosition(_range.Start)}/{_root.GetOffsetToPosition(_range.End)} " +
            $"saved={_root.GetOffsetToPosition(_savedStart)}/{_root.GetOffsetToPosition(_savedEnd)} " +
            $"identity={ReferenceEquals(_savedStart, _range.Start)}/{ReferenceEquals(_savedEnd, _range.End)} " +
            $"gravity={_range.Start.LogicalDirection}/{_range.End.LogicalDirection} {ObserveAnchors()}";

        /// <summary>Checks every original symbol offset, owner identity, and logical direction.</summary>
        /// <returns>The exact anchor state and retained-gravity check.</returns>
        private string ObserveAnchors()
        {
            const int DirectionsPerSymbol = 2;
            var positions = new List<string>();
            bool gravityPreserved = true;
            for (int index = 0; index < _anchors.Count; index++)
            {
                var pointer = _anchors[index];
                positions.Add($"{_root.GetOffsetToPosition(pointer)}/{Parent(pointer.Parent)}");
                var expected = index % DirectionsPerSymbol == 0 ? LogicalDirection.Backward : LogicalDirection.Forward;
                gravityPreserved &= pointer.LogicalDirection == expected;
            }

            return $"anchors={string.Join('|', positions)} anchorGravityPreserved={gravityPreserved}";
        }

        /// <summary>Verifies original successful collection identities and the surviving-run caret.</summary>
        /// <returns>The final graph and caret checks.</returns>
        private string SuccessfulGraph()
        {
            bool retained = _block.Inlines.Count == 1 && ReferenceEquals(_block.Inlines.FirstInline, _span)
                && ReferenceEquals(_block.Inlines.LastInline, _span) && _span.Inlines.Count == 1
                && ReferenceEquals(_span.Inlines.FirstInline, _second) && ReferenceEquals(_span.Inlines.LastInline, _second);
            return $"retainedGraph={retained} caretAtSecond={_range.Start.CompareTo(_second.ContentStart) == 0}/{_range.End.CompareTo(_second.ContentStart) == 0}";
        }

        /// <summary>Names original owners by reference identity.</summary>
        /// <param name="owner">The observed parent.</param>
        /// <returns>The native parent label, or an unexpected-owner marker.</returns>
        private string Parent(object? owner)
        {
            if (owner is null)
            {
                return "null";
            }

            if (ReferenceEquals(owner, _span))
            {
                return "Span";
            }

            if (ReferenceEquals(owner, _first))
            {
                return First;
            }

            if (ReferenceEquals(owner, _second))
            {
                return "second";
            }

            return ReferenceEquals(owner, _block) ? "TextBlock" : "other";
        }
    }
}
