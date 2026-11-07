// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native initialization boundary for generated span split shells.</summary>
[NotInParallel]
public sealed class TextPointerSpanSplitInitializationTests
{
    /// <summary>Registered-only paragraph splitting retains the custom span subtype and callback timing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredCustomSpanRetainsInitializationBehavior()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(SwitchName, out var previous);
        RPF.TextElementSplitTypeRegistry.Register(typeof(ObservedSpan));
        AppContext.SetSwitch(SwitchName, false);
        try
        {
            var actual = await OnSta(static () => Capture("normal"));
            await Assert.That(actual.Initials.Count).IsEqualTo(1);
            await Assert.That(actual.Initials[0].Shell).IsTypeOf<ObservedSpan>();
            await Assert.That(actual.Initials[0].Parent).IsTrue();
            await Assert.That(actual.Text).IsEqualTo("ab\r\ncd\r\n");
            await Assert.That(actual.Outcome).IsEqualTo("success");
        }
        finally
        {
            AppContext.SetSwitch(SwitchName, hadSwitch ? previous : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Observes a connected nested shell before it is lifted into a second paragraph.</summary>
    /// <param name="scenario">The initialization mutation or exception.</param>
    /// <param name="text">The native final document text.</param>
    /// <param name="blocks">The native final paragraph count.</param>
    /// <param name="originalCount">The native final original span child count.</param>
    /// <param name="shellCount">The native final shell child count.</param>
    /// <param name="parent">The native final shell parent.</param>
    /// <param name="outcome">The exception result.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("normal", "ab\r\ncd\r\n", 2, 2, 1, "paragraph", "success")]
    [Arguments("throw", "abcd\r\n", 1, 3, 1, "original", "callback")]
    [Arguments("add", "ab\r\ncdXYZ\r\n", 2, 2, 2, "paragraph", "success")]
    [Arguments("add-throw", "abcdXYZ\r\n", 1, 3, 2, "original", "callback")]
    [Arguments("clear", "\r\n", 1, 0, 1, "detached", "disconnected")]
    [Arguments("clear-throw", "\r\n", 1, 0, 1, "detached", "callback")]
    [Arguments("remove", "ab\r\n", 1, 2, 1, "detached", "disconnected")]
    [Arguments("remove-throw", "ab\r\n", 1, 2, 1, "detached", "callback")]
    public async Task ShellInitializationPublishesNativePhysicalTree(string scenario, string text, int blocks, int originalCount, int shellCount, string parent, string outcome)
    {
        const int InitialChildren = 3;
        var actual = await OnSta(() => Capture(scenario));
        await Assert.That(actual.Initials.Count).IsEqualTo(1);
        var initial = actual.Initials[0];
        await Assert.That(initial.Parent).IsTrue();
        await Assert.That(initial.Initialized).IsTrue();
        await Assert.That(initial.OriginalCount).IsEqualTo(InitialChildren);
        await Assert.That(initial.ShellCount).IsEqualTo(1);
        await Assert.That(initial.ShellIsLast).IsTrue();
        await Assert.That(initial.ChildIsOriginal).IsTrue();
        await Assert.That(initial.Text).IsEqualTo("abcd");
        await Assert.That(actual.Text).IsEqualTo(text);
        await Assert.That(actual.Blocks).IsEqualTo(blocks);
        await Assert.That(actual.OriginalCount).IsEqualTo(originalCount);
        await Assert.That(actual.ShellCount).IsEqualTo(shellCount);
        await Assert.That(actual.Parent).IsEqualTo(parent);
        await Assert.That(actual.Outcome).IsEqualTo(outcome);
        await Assert.That(actual.InitializedAfter).IsTrue();
        await Assert.That(actual.ShellRetainsOriginalChild).IsTrue();
    }

    /// <summary>Preserves the original run and its live pointers when an empty edge sibling initializes.</summary>
    /// <param name="paragraphBreak">Whether to split the paragraph.</param>
    /// <param name="offset">The run boundary.</param>
    /// <param name="throws">Whether initialization throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0, false)]
    [Arguments(false, 0, true)]
    [Arguments(false, 2, false)]
    [Arguments(false, 2, true)]
    [Arguments(true, 0, false)]
    [Arguments(true, 0, true)]
    [Arguments(true, 2, false)]
    [Arguments(true, 2, true)]
    public async Task RunEdgeSplitKeepsOriginalIdentity(bool paragraphBreak, int offset, bool throws)
    {
        const int SplitBlockCount = 2;
        var actual = await OnSta(() => CaptureRunEdge(paragraphBreak, offset, throws));
        await Assert.That(actual.Initial.Count).IsEqualTo(1);
        await Assert.That(actual.Initial[0].Connected).IsTrue();
        await Assert.That(actual.Initial[0].Ordered).IsTrue();
        await Assert.That(actual.Initial[0].CopiedFormatting).IsTrue();
        await Assert.That(actual.OriginalText).IsEqualTo("cd");
        await Assert.That(actual.Backward).IsTrue();
        await Assert.That(actual.Forward).IsTrue();
        await Assert.That(actual.FailureIsExpected).IsEqualTo(throws);
        await Assert.That(actual.Blocks).IsEqualTo(paragraphBreak && !throws ? SplitBlockCount : 1);
        var expected = offset == 0 ? "\r\ncd\r\n" : "cd\r\n\r\n";
        if (throws)
        {
            expected = "cd\r\n";
        }

        await Assert.That(actual.Text).IsEqualTo(expected);
    }

    /// <summary>Captures native-visible creation and live pointer positions at a run edge.</summary>
    /// <param name="paragraphBreak">Whether to split the paragraph.</param>
    /// <param name="offset">The original run's text boundary.</param>
    /// <param name="throws">Whether initialization throws.</param>
    /// <returns>The observed edge state.</returns>
    private static (
        List<(bool Connected, bool Ordered, bool CopiedFormatting)> Initial,
        string OriginalText,
        bool Backward,
        bool Forward,
        bool FailureIsExpected,
        int Blocks,
        string Text) CaptureRunEdge(bool paragraphBreak, int offset, bool throws)
    {
        const double OriginalFontSize = 27;
        const double FontSizeTolerance = 1e-10;
        var original = new ObservedEdgeRun { Text = "cd", FontSize = OriginalFontSize };
        var paragraph = new Paragraph(original);
        var document = new FlowDocument(paragraph);
        var position = original.ContentStart.GetPositionAtOffset(offset)!;
        var backward = position.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forward = position.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var failure = new InvalidOperationException("edge-init-failure");
        List<(bool Connected, bool Ordered, bool CopiedFormatting)> initial = [];
        ObservedEdgeRun.Initializing = copy =>
        {
            var sibling = offset == 0 ? paragraph.Inlines.FirstInline : paragraph.Inlines.LastInline;
            initial.Add((ReferenceEquals(copy.Parent, paragraph), ReferenceEquals(sibling, copy), Math.Abs(copy.FontSize - OriginalFontSize) < FontSizeTolerance));
            if (!throws)
            {
                return;
            }

            throw failure;
        };
        Exception? caught = null;
        try
        {
            _ = paragraphBreak ? position.InsertParagraphBreak() : position.InsertLineBreak();
        }
        catch (Exception error)
        {
            caught = error;
        }
        finally
        {
            ObservedEdgeRun.Initializing = null;
        }

        var edge = offset == 0 ? original.ContentStart : original.ContentEnd;
        return (
            initial,
            original.Text,
            backward.CompareTo(edge) == 0,
            forward.CompareTo(edge) == 0,
            ReferenceEquals(caught, failure),
            document.Blocks.Count,
            new TextRange(document.ContentStart, document.ContentEnd).Text);
    }

    /// <summary>Captures callback-visible and final tree state.</summary>
    /// <param name="scenario">The selected mutation.</param>
    /// <returns>The native-comparable state.</returns>
    private static (
        List<(ObservedSpan Shell, bool Parent, bool Initialized, int OriginalCount, int ShellCount, bool ShellIsLast, bool ChildIsOriginal, string Text)> Initials,
        string Text,
        int Blocks,
        int OriginalCount,
        int ShellCount,
        string Parent,
        string Outcome,
        bool InitializedAfter,
        bool ShellRetainsOriginalChild) Capture(string scenario)
    {
        var second = new Run("cd");
        var original = new ObservedSpan();
        original.Inlines.Add(new Run("ab"));
        original.Inlines.Add(second);
        var paragraph = new Paragraph(original);
        var document = new FlowDocument(paragraph);
        var failure = new InvalidOperationException("span-init-failure");
        List<(ObservedSpan Shell, bool Parent, bool Initialized, int OriginalCount, int ShellCount, bool ShellIsLast, bool ChildIsOriginal, string Text)> initials = [];
        ObservedSpan.Initializing = current =>
        {
            initials.Add((
                current,
                ReferenceEquals(current.Parent, original),
                current.IsInitialized,
                original.Inlines.Count,
                current.Inlines.Count,
                ReferenceEquals(original.Inlines.LastInline, current),
                ReferenceEquals(current.Inlines.FirstInline, second),
                new TextRange(original.ContentStart, original.ContentEnd).Text));
            Mutate(scenario, current, original, failure);
        };
        Exception? actualFailure = null;
        try
        {
            _ = second.ContentStart.InsertParagraphBreak();
        }
        catch (Exception error)
        {
            actualFailure = error;
        }
        finally
        {
            ObservedSpan.Initializing = null;
        }

        var shell = initials[0].Shell;
        var parent = shell.Parent switch { null => "detached", Paragraph => "paragraph", _ => "original" };
        return (
            initials,
            new TextRange(document.ContentStart, document.ContentEnd).Text,
            document.Blocks.Count,
            original.Inlines.Count,
            shell.Inlines.Count,
            parent,
            GetOutcome(actualFailure, failure),
            shell.IsInitialized,
            ReferenceEquals(shell.Inlines.FirstInline, second));
    }

    /// <summary>Applies the callback mutation before an optional exception.</summary>
    /// <param name="scenario">The selected operation.</param>
    /// <param name="shell">The new nested shell.</param>
    /// <param name="original">The original span.</param>
    /// <param name="failure">The callback exception.</param>
    private static void Mutate(string scenario, ObservedSpan shell, ObservedSpan original, Exception failure)
    {
        if (scenario.StartsWith("add", StringComparison.Ordinal))
        {
            shell.Inlines.Add(new Run("XYZ"));
        }

        if (scenario.StartsWith("clear", StringComparison.Ordinal))
        {
            original.Inlines.Clear();
        }

        if (scenario.StartsWith("remove", StringComparison.Ordinal))
        {
            _ = original.Inlines.Remove(shell);
        }

        if (!scenario.EndsWith("throw", StringComparison.Ordinal))
        {
            return;
        }

        throw failure;
    }

    /// <summary>Classifies success and preserves exact callback exception identity.</summary>
    /// <param name="actual">The observed exception.</param>
    /// <param name="failure">The callback exception.</param>
    /// <returns>The native outcome label.</returns>
    private static string GetOutcome(Exception? actual, Exception failure)
    {
        if (actual is null)
        {
            return "success";
        }

        if (ReferenceEquals(actual, failure))
        {
            return "callback";
        }

        return actual is ArgumentException ? "disconnected" : actual.GetType().Name;
    }

    /// <summary>Runs document operations on a fresh STA thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation.</param>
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

    /// <summary>Exposes initialization of an empty run sibling.</summary>
    public sealed class ObservedEdgeRun : Run
    {
        /// <summary>Gets or sets the current test's callback.</summary>
        internal static Action<ObservedEdgeRun>? Initializing { get; set; }

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            Initializing?.Invoke(this);
            base.OnInitialized(e);
        }
    }

    /// <summary>Exposes the generated shell initialization callback.</summary>
    public sealed class ObservedSpan : Span
    {
        /// <summary>Gets or sets the current test's callback.</summary>
        internal static Action<ObservedSpan>? Initializing { get; set; }

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            Initializing?.Invoke(this);
            base.OnInitialized(e);
        }
    }
}
