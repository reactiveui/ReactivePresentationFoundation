// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks hosted text editing against native WPF.</summary>
[NotInParallel]
public sealed class TextBlockHostTextEditingParityTests
{
    /// <summary>The simple text layout.</summary>
    private const string SimpleLayout = "simple";

    /// <summary>The empty layout.</summary>
    private const string EmptyLayout = "empty";

    /// <summary>The replacement source value.</summary>
    private const string UpdatedValue = "updated";

    /// <summary>The layout viewport dimension.</summary>
    private const double Extent = 100;

#if !NATIVE_WPF
    /// <summary>The previously registered text measurer.</summary>
    private ITextMeasurer? _previousMeasurer;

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

    /// <summary>Inserts at hosted symbol boundaries with native gravity and run identity.</summary>
    /// <param name="layout">The host layout.</param>
    /// <param name="offset">The insertion symbol offset.</param>
    /// <param name="forward">Whether the insertion pointer has forward gravity.</param>
    /// <param name="inserted">The inserted text.</param>
    /// <param name="expected">The resulting range and run projection.</param>
    /// <param name="offsets">The backward and forward pointer offsets.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(EmptyLayout, 0, false, "X", "X~X", "0,3")]
    [Arguments(EmptyLayout, 0, true, "", "~", "0,2")]
    [Arguments(SimpleLayout, 0, false, "X", "Xabc~Xabc", "0,0")]
    [Arguments(SimpleLayout, 1, true, "X", "Xabc~Xabc", "1,2")]
    [Arguments(SimpleLayout, 2, false, "X", "aXbc~aXbc", "2,3")]
    [Arguments(SimpleLayout, 4, true, "X", "abcX~abcX", "4,5")]
    [Arguments(SimpleLayout, 5, false, "X", "abcX~abcX", "6,6")]
    [Arguments(SimpleLayout, 5, true, "X", "Xabc~Xabc", "6,6")]
    [Arguments("span", 1, true, "X", "Xabc~Xabc", "1,1")]
    [Arguments("span", 7, true, "X", "Xabc~Xabc", "8,8")]
    [Arguments("mixed", 6, false, "X", "abcX\r\nd~abcX|d", "7,7")]
    [Arguments("mixed", 6, true, "X", "abc\r\nXd~abc|Xd", "6,6")]
    [Arguments("break", 2, true, "X", "X~X", "5,5")]
    [Arguments("two", 3, false, "X", "aXb~aX|b", "4,4")]
    [Arguments("two", 3, true, "X", "aXb~a|Xb", "3,3")]
    public async Task InsertAtHostBoundary(string layout, int offset, bool forward, string inserted, string expected, string offsets)
    {
        var result = await OnSta(() => CaptureInsert(layout, offset, forward, inserted));
        var parts = expected.Split('~');
        var positions = Array.ConvertAll(offsets.Split(','), int.Parse);
        await Assert.That(result.Range).IsEqualTo(parts[0]);
        await Assert.That(result.Runs).IsEqualTo(parts[1]);
        await Assert.That(result.Backward).IsEqualTo(positions[0]);
        await Assert.That(result.Forward).IsEqualTo(positions[1]);
        await Assert.That(result.Text).IsEqualTo(layout == SimpleLayout ? "abc" : string.Empty);
    }

    /// <summary>Creates the native inline scope around consecutive line breaks.</summary>
    /// <param name="layout">The physical inline topology.</param>
    /// <param name="offset">The requested symbol offset.</param>
    /// <param name="forward">Whether the insertion position has forward gravity.</param>
    /// <param name="tree">The resulting inline topology.</param>
    /// <param name="text">The resulting range text.</param>
    /// <param name="offsets">The live backward and forward positions.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("breaks", 0, false, "LineBreak|Run(X)|LineBreak", "X", "0,0")]
    [Arguments("breaks", 2, true, "LineBreak|Run(X)|LineBreak", "X", "2,5")]
    [Arguments("breaks", 4, true, "LineBreak|Run(X)|LineBreak", "X", "7,7")]
    [Arguments("break-span", 2, false, "LineBreak|Run(X)|Span()", "X", "2,5")]
    [Arguments("break-span", 3, true, "LineBreak|Span(Run(X))", "X", "3,6")]
    [Arguments("break-ui", 2, true, "LineBreak|Run(X)|InlineUIContainer", "X", "2,5")]
    [Arguments("nested-breaks", 2, false, "Span(Run(X)|LineBreak|LineBreak)", "X\r\n\r\n", "5,5")]
    [Arguments("nested-breaks", 2, true, "Span(LineBreak|Run(X)|LineBreak)", "\r\nX\r\n", "2,2")]
    [Arguments("nested-breaks", 4, true, "Span(LineBreak|LineBreak|Run(X))", "\r\n\r\nX", "4,4")]
    [Arguments("run-breaks", 4, false, "Run(aX)|LineBreak|LineBreak", "aX\r\n", "5,5")]
    [Arguments("run-breaks", 4, true, "Run(a)|LineBreak|Run(X)|LineBreak", "a\r\nX", "4,4")]
    [Arguments("run-breaks", 7, true, "Run(a)|LineBreak|Run(X)|LineBreak", "a\r\nX", "10,10")]
    public async Task InsertAroundLineBreaks(string layout, int offset, bool forward, string tree, string text, string offsets)
    {
        var result = await OnSta(() => CaptureInlineInsertion(layout, offset, forward));
        var expected = Array.ConvertAll(offsets.Split(','), int.Parse);
        await Assert.That(result.Tree).IsEqualTo(tree);
        await Assert.That(result.Text).IsEqualTo(text);
        await Assert.That(result.Backward).IsEqualTo(expected[0]);
        await Assert.That(result.Forward).IsEqualTo(expected[1]);
    }

    /// <summary>Checks every host caret near line breaks and other inline objects.</summary>
    /// <param name="layout">The host topology.</param>
    /// <param name="forward">The native forward insertion offsets.</param>
    /// <param name="backward">The native backward insertion offsets.</param>
    /// <param name="legal">The native insertion-position flags.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("breaks", "2,2,2,2,2", "2,2,2,2,2", "00100")]
    [Arguments("break-span", "2,3,3,3,3", "2,2,2,2,2", "00110")]
    [Arguments("break-ui", "2,2,2,2,2,2", "2,2,2,2,2,2", "001000")]
    [Arguments("run-breaks", "1,1,2,2,5,5,5,5", "1,1,2,2,2,5,5,5", "01100100")]
    public async Task LineBreakCaretPositionsMatchNative(string layout, string forward, string backward, string legal)
    {
        var rows = await OnSta(() => CaptureLineBreakCarets(layout));
        var expectedForward = Array.ConvertAll(forward.Split(','), int.Parse);
        var expectedBackward = Array.ConvertAll(backward.Split(','), int.Parse);
        await Assert.That(rows.Count).IsEqualTo(expectedForward.Length);
        for (var index = 0; index < rows.Count; index++)
        {
            await Assert.That(rows[index].Forward).IsEqualTo(expectedForward[index]);
            await Assert.That(rows[index].Backward).IsEqualTo(expectedBackward[index]);
            await Assert.That(rows[index].Legal).IsEqualTo(legal[index] == '1');
        }
    }

    /// <summary>Run deletion retains signed counts and pointer offsets.</summary>
    /// <param name="offset">The source symbol offset.</param>
    /// <param name="count">The requested deletion.</param>
    /// <param name="deleted">The native signed result.</param>
    /// <param name="text">The resulting range text.</param>
    /// <param name="expectedOffset">The surviving symbol offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 1, 0, "abc", 0)]
    [Arguments(1, 1, 1, "bc", 1)]
    [Arguments(2, -1, -1, "bc", 1)]
    [Arguments(3, 1, 1, "ab", 3)]
    [Arguments(5, -1, 0, "abc", 5)]
    public async Task DeleteHostedRunText(int offset, int count, int deleted, string text, int expectedOffset)
    {
        var result = await OnSta(() =>
        {
            var block = MakeBlock(SimpleLayout);
            var root = block.ContentStart;
            var position = root.GetPositionAtOffset(offset)!;
            var actual = position.DeleteTextInRun(count);
            return (actual, new TextRange(root, block.ContentEnd).Text, Pointer: root.GetOffsetToPosition(position), Property: block.Text);
        });
        await Assert.That(result.actual).IsEqualTo(deleted);
        await Assert.That(result.Text).IsEqualTo(text);
        await Assert.That(result.Pointer).IsEqualTo(expectedOffset);
        await Assert.That(result.Property).IsEqualTo("abc");
    }

    /// <summary>Text projection follows native layout activation.</summary>
    /// <param name="layout">The host layout.</param>
    /// <param name="measured">Whether layout was activated.</param>
    /// <param name="text">The final Text property.</param>
    /// <param name="events">The observed Text property publications.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(EmptyLayout, false, "", "")]
    [Arguments(EmptyLayout, true, "X", "|X")]
    [Arguments(SimpleLayout, false, "abc", "")]
    [Arguments(SimpleLayout, true, "aXbc", "aXbc")]
    [Arguments("explicit", false, "", "")]
    [Arguments("explicit", true, "aXbc", "aXbc")]
    public async Task TextProjectionUsesNativeActivation(string layout, bool measured, string text, string events)
    {
        var result = await OnSta(() => CaptureProjection(layout, measured));
        await Assert.That(result.Text).IsEqualTo(text);
        await Assert.That(result.Events).IsEqualTo(events);
        await Assert.That(result.Range).IsEqualTo(layout == EmptyLayout ? "X" : "aXbc");
    }

    /// <summary>Subscribing to Text does not replace existing inline content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObservingTextPreservesInlineContent()
    {
        var result = await OnSta(static () =>
        {
            var block = MakeBlock("explicit");
            var original = block.Inlines.FirstInline;
            DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, static (_, _) => { });
            return (Same: ReferenceEquals(original, block.Inlines.FirstInline), block.Inlines.Count, new TextRange(block.ContentStart, block.ContentEnd).Text);
        });
        await Assert.That(result.Same).IsTrue();
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Text).IsEqualTo("abc");
    }

    /// <summary>Each empty inline addition publishes its physical text change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedEmptyInlinesPublishTextChanges()
    {
        const int ExpectedCount = 2;
        var result = await OnSta(static () =>
        {
            var block = new TextBlock();
            block.Measure(new(Extent, Extent));
            List<string> events = [];
            DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) => events.Add(block.Text));
            block.Inlines.Add(new Run());
            block.Inlines.Add(new Run());
            return (events.Count, Text: string.Join("|", events), block.Inlines.Count);
        });
        await Assert.That(result.Item1).IsEqualTo(ExpectedCount);
        await Assert.That(result.Text).IsEqualTo("|");
        await Assert.That(result.Item3).IsEqualTo(ExpectedCount);
    }

    /// <summary>Equal inline content respects the existing binding's native publication behavior.</summary>
    /// <param name="mode">The source binding mode.</param>
    /// <param name="styled">Whether the binding is supplied by a style.</param>
    /// <param name="retained">Whether native retains the expression.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay, false, false)]
    [Arguments(BindingMode.TwoWay, false, true)]
    public async Task EqualInlineContentRespectsBinding(BindingMode mode, bool styled, bool retained)
    {
        var result = await OnSta(() => CaptureBoundEmptyInline(mode, styled));
        await Assert.That(result.BeforeText).IsEqualTo("abc");
        await Assert.That(result.AfterText).IsEqualTo("abc");
        await Assert.That(result.AfterRange).IsEqualTo("abc");
        await Assert.That(result.AfterEvents).IsEqualTo(0);
        await Assert.That(result.SameExpression).IsEqualTo(retained);
        await Assert.That(result.AfterWrites).IsEqualTo(retained ? 1 : 0);
        await Assert.That(result.FinalText).IsEqualTo(retained ? UpdatedValue : "abc");
        await Assert.That(result.FinalEvents).IsEqualTo(retained ? 1 : 0);
    }

    /// <summary>Equal physical edits honor the binding's source-update trigger.</summary>
    /// <param name="trigger">The source-update trigger.</param>
    /// <param name="addedWrites">The source writes after insertion.</param>
    /// <param name="addedDirty">Whether insertion leaves a pending target value.</param>
    /// <param name="focusWrites">The source writes after focus loss.</param>
    /// <param name="focusDirty">Whether a pending value remains after focus loss.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(UpdateSourceTrigger.PropertyChanged, 1, false, 1, false)]
    [Arguments(UpdateSourceTrigger.LostFocus, 0, true, 1, false)]
    [Arguments(UpdateSourceTrigger.Explicit, 0, true, 0, true)]
    public async Task EqualInlineContentRespectsUpdateTrigger(UpdateSourceTrigger trigger, int addedWrites, bool addedDirty, int focusWrites, bool focusDirty)
    {
        var result = await OnSta(() => CaptureBindingTrigger(trigger));
        await Assert.That(result.AddedWrites).IsEqualTo(addedWrites);
        await Assert.That(result.AddedDirty).IsEqualTo(addedDirty);
        await Assert.That(result.FocusWrites).IsEqualTo(focusWrites);
        await Assert.That(result.FocusDirty).IsEqualTo(focusDirty);
        await Assert.That(result.FinalWrites).IsEqualTo(focusWrites + 1);
        await Assert.That(result.FinalDirty).IsFalse();
        await Assert.That(result.Events).IsEqualTo(0);
        await Assert.That(result.SameExpression).IsTrue();
    }

    /// <summary>Source setters can reenter or reject an equal physical target update.</summary>
    /// <param name="mode">The source-setter behavior.</param>
    /// <param name="text">The final Text property.</param>
    /// <param name="sourceText">The final source value.</param>
    /// <param name="writes">The source write count.</param>
    /// <param name="events">The target notification count.</param>
    /// <param name="retained">Whether the original expression survives.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("replace", "Q", "Q", 2, 2, true)]
    [Arguments("remove", "", "abc", 1, 1, false)]
    [Arguments("throw", "abc", "abc", 1, 0, true)]
    public async Task EqualInlineBindingSourceCanReenter(string mode, string text, string sourceText, int writes, int events, bool retained)
    {
        var result = await OnSta(() => CaptureBindingSourceReentry(mode));
        await Assert.That(result.Text).IsEqualTo(text);
        await Assert.That(result.SourceText).IsEqualTo(sourceText);
        await Assert.That(result.Range).IsEqualTo("abc");
        await Assert.That(result.Writes).IsEqualTo(writes);
        await Assert.That(result.Events).IsEqualTo(events);
        await Assert.That(result.Retained).IsEqualTo(retained);
        await Assert.That(result.Error).IsNull();
    }

    /// <summary>Nested and outer target notifications preserve native reentry and exception order.</summary>
    /// <param name="mode">The notification behavior.</param>
    /// <param name="text">The final target and source text.</param>
    /// <param name="writes">The source write count.</param>
    /// <param name="trace">The synchronous notification order.</param>
    /// <param name="throws">Whether the outer caller sees the callback exception.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("one-throw", "Q", 2, "enter|Q|Q", false)]
    [Arguments("two-throw", "Q", 2, "enter|Q|exit|Q", true)]
    [Arguments("one-replace", "Z", 3, "enter|Q|Z|exit|Z", false)]
    [Arguments("two-replace", "Z", 3, "enter|Q|exit|Q|Z", false)]
    public async Task EqualInlineBindingNotificationsPreserveReentry(string mode, string text, int writes, string trace, bool throws)
    {
        var result = await OnSta(() => CaptureBindingNotificationReentry(mode));
        await Assert.That(result.Text).IsEqualTo(text);
        await Assert.That(result.Source).IsEqualTo(text);
        await Assert.That(result.Range).IsEqualTo("abc");
        await Assert.That(result.Writes).IsEqualTo(writes);
        await Assert.That(result.Trace).IsEqualTo(trace);
        await Assert.That(result.Error).IsEqualTo(throws);
        await Assert.That(result.Retained).IsTrue();
    }

    /// <summary>Resource-backed values retain native expression-specific notification behavior.</summary>
    /// <param name="styled">Whether the resource comes from a style.</param>
    /// <param name="notifications">The native notification count.</param>
    /// <param name="finalNotifications">The native count after changing the resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0, 0)]
    public async Task EqualInlineContentRespectsDynamicResource(bool styled, int notifications, int finalNotifications)
    {
        var result = await OnSta(() =>
        {
            var block = new TextBlock();
            block.Resources["key"] = "abc";
            if (styled)
            {
                var style = new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(TextBlock.TextProperty, new DynamicResourceExtension("key")));
                block.Style = style;
            }
            else
            {
                block.SetResourceReference(TextBlock.TextProperty, "key");
            }

            block.Measure(new(Extent, Extent));
            block.Arrange(new(block.DesiredSize));
            PumpBindings();
            var before = block.Text;
            var original = block.ReadLocalValue(TextBlock.TextProperty);
            var events = 0;
            DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) => events++);
            block.Inlines.Add(new Run());
            var afterEvents = events;
            var same = ReferenceEquals(original, block.ReadLocalValue(TextBlock.TextProperty));
            PumpBindings();
            block.Resources["key"] = UpdatedValue;
            PumpBindings();
            return (before, Property: block.Text, afterEvents, events, same, new TextRange(block.ContentStart, block.ContentEnd).Text);
        });
        await Assert.That(result.before).IsEqualTo("abc");
        await Assert.That(result.Property).IsEqualTo("abc");
        await Assert.That(result.afterEvents).IsEqualTo(notifications);
        await Assert.That(result.events).IsEqualTo(finalNotifications);
        await Assert.That(result.same).IsFalse();
        await Assert.That(result.Text).IsEqualTo("abc");
    }

    /// <summary>Empty-host callbacks see a committed shell before its text is inserted.</summary>
    /// <param name="replace">Whether the first callback assigns Text.</param>
    /// <param name="throws">Whether the first callback throws.</param>
    /// <param name="events">The native callback sequence.</param>
    /// <param name="count">The number of callbacks.</param>
    /// <param name="text">The final Text property.</param>
    /// <param name="range">The final physical text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, "|X", 2, "X", "X")]
    [Arguments(false, true, "", 1, "", "")]
    [Arguments(true, false, "|Q|X", 3, "X", "X")]
    [Arguments(true, true, "|Q", 2, "Q", "")]
    public async Task EmptyInsertionCallbacksSeeCommittedShell(bool replace, bool throws, string events, int count, string text, string range)
    {
        var result = await OnSta(() => CaptureEmptyInsertionCallback(replace, throws));
        await Assert.That(result.Events).IsEqualTo(events);
        await Assert.That(result.Count).IsEqualTo(count);
        await Assert.That(result.Text).IsEqualTo(text);
        await Assert.That(result.Range).IsEqualTo(range);
        await Assert.That(result.ShellVisible).IsTrue();
        await Assert.That(result.Children).IsEqualTo(1);
        await Assert.That(result.Error).IsEqualTo(throws);
    }

    /// <summary>Projection callbacks observe committed text and preserve native reentry.</summary>
    /// <param name="replace">Whether the callback assigns Text.</param>
    /// <param name="throws">Whether the callback throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ProjectionCallbacksSeeCommittedEdit(bool replace, bool throws)
    {
        const int InsertedEndOffset = 3;
        var result = await OnSta(() => CaptureProjectionCallback(replace, throws));
        await Assert.That(result.Events).IsEqualTo(replace ? "aXbc|Q" : "aXbc");
        await Assert.That(result.RunText).IsEqualTo("aXbc");
        await Assert.That(result.Range).IsEqualTo("aXbc");
        await Assert.That(result.Text).IsEqualTo(replace ? "Q" : "aXbc");
        await Assert.That(result.Attached).IsTrue();
        await Assert.That(result.Error).IsEqualTo(throws);
        await Assert.That(result.Offset).IsEqualTo(InsertedEndOffset);
        await Assert.That(result.EveryCallbackSeesCommit).IsTrue();
    }

    /// <summary>Captures expression ownership and notifications around an equal physical update.</summary>
    /// <param name="mode">The source binding mode.</param>
    /// <param name="styled">Whether to apply the binding through a style.</param>
    /// <returns>The native binding observations.</returns>
    private static (string BeforeText, string AfterText, string AfterRange, int AfterEvents, bool SameExpression, int AfterWrites, string FinalText, int FinalEvents)
        CaptureBoundEmptyInline(BindingMode mode, bool styled)
    {
        var source = new BindingSource();
        var block = new TextBlock();
        var binding = new Binding(nameof(BindingSource.Value))
        {
            Source = source,
            Mode = mode,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        };
        if (styled)
        {
            var style = new Style(typeof(TextBlock));
            style.Setters.Add(new Setter(TextBlock.TextProperty, binding));
            block.Style = style;
        }
        else
        {
            _ = BindingOperations.SetBinding(block, TextBlock.TextProperty, binding);
        }

        block.Measure(new(Extent, Extent));
        block.Arrange(new(block.DesiredSize));
        PumpBindings();
        var original = BindingOperations.GetBindingExpression(block, TextBlock.TextProperty);
        var before = block.Text;
        var events = 0;
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) => events++);
        block.Inlines.Add(new Run());
        var afterText = block.Text;
        var afterRange = new TextRange(block.ContentStart, block.ContentEnd).Text;
        var afterEvents = events;
        var sameExpression = ReferenceEquals(original, BindingOperations.GetBindingExpression(block, TextBlock.TextProperty));
        var afterWrites = source.Writes;
        source.Value = UpdatedValue;
        PumpBindings();
        return (before, afterText, afterRange, afterEvents, sameExpression, afterWrites, block.Text, events);
    }

    /// <summary>Captures dirty state and source writes at each trigger boundary.</summary>
    /// <param name="trigger">The source-update trigger.</param>
    /// <returns>The binding observations.</returns>
    private static (int AddedWrites, bool AddedDirty, int FocusWrites, bool FocusDirty, int FinalWrites, bool FinalDirty, int Events, bool SameExpression)
        CaptureBindingTrigger(UpdateSourceTrigger trigger)
    {
        var source = new BindingSource();
        var block = new TextBlock();
        _ = BindingOperations.SetBinding(block, TextBlock.TextProperty, new Binding(nameof(BindingSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = trigger,
        });
        block.Measure(new(Extent, Extent));
        block.Arrange(new(block.DesiredSize));
        PumpBindings();
        var binding = BindingOperations.GetBindingExpression(block, TextBlock.TextProperty)!;
        var events = 0;
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) => events++);
        block.Inlines.Add(new Run());
        var added = (source.Writes, binding.IsDirty);
        block.RaiseEvent(new(UIElement.LostFocusEvent));
        var focus = (source.Writes, binding.IsDirty);
        binding.UpdateSource();
        return (added.Writes, added.IsDirty, focus.Writes, focus.IsDirty, source.Writes, binding.IsDirty, events,
            ReferenceEquals(binding, BindingOperations.GetBindingExpression(block, TextBlock.TextProperty)));
    }

    /// <summary>Captures native reentry during an equal target-to-source transfer.</summary>
    /// <param name="mode">The source-setter action.</param>
    /// <returns>The final values and observed event counts.</returns>
    private static (string Text, string SourceText, string Range, int Writes, int Events, bool Retained, Exception? Error) CaptureBindingSourceReentry(string mode)
    {
        var source = new BindingSource();
        var block = new TextBlock();
        _ = BindingOperations.SetBinding(block, TextBlock.TextProperty, new Binding(nameof(BindingSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        block.Measure(new(Extent, Extent));
        block.Arrange(new(block.DesiredSize));
        PumpBindings();
        var binding = BindingOperations.GetBindingExpression(block, TextBlock.TextProperty);
        var events = 0;
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) => events++);
        source.OnWrite = () => ReenterBindingSource(source, block, mode);
        Exception? error = null;
        try
        {
            block.Inlines.Add(new Run());
        }
        catch (Exception exception)
        {
            error = exception;
        }

        return (block.Text, source.Value, new TextRange(block.ContentStart, block.ContentEnd).Text, source.Writes, events,
            ReferenceEquals(binding, BindingOperations.GetBindingExpression(block, TextBlock.TextProperty)), error);
    }

    /// <summary>Performs one bounded reentrant source-setter action.</summary>
    /// <param name="source">The binding source.</param>
    /// <param name="block">The target block.</param>
    /// <param name="mode">The requested action.</param>
    private static void ReenterBindingSource(BindingSource source, TextBlock block, string mode)
    {
        if (source.Writes != 1)
        {
            return;
        }

        if (mode == "replace")
        {
            block.Text = "Q";
        }
        else if (mode == "remove")
        {
            BindingOperations.ClearBinding(block, TextBlock.TextProperty);
        }
        else
        {
            throw new InvalidOperationException("source callback");
        }
    }

    /// <summary>Records reentrant callbacks around a nested source-setter target write.</summary>
    /// <param name="mode">The callback action and position.</param>
    /// <returns>The resulting values and callback trace.</returns>
    private static (string Text, string Source, string Range, int Writes, string Trace, bool Error, bool Retained)
        CaptureBindingNotificationReentry(string mode)
    {
        var source = new BindingSource();
        var block = new TextBlock();
        _ = BindingOperations.SetBinding(block, TextBlock.TextProperty, new Binding(nameof(BindingSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        block.Measure(new(Extent, Extent));
        block.Arrange(new(block.DesiredSize));
        PumpBindings();
        var binding = BindingOperations.GetBindingExpression(block, TextBlock.TextProperty);
        var expected = new InvalidOperationException("target callback");
        List<string> trace = [];
        var events = 0;
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) =>
        {
            events++;
            trace.Add(block.Text);
            ApplyBindingNotificationAction(block, mode, events, expected);
        });
        source.OnWrite = () =>
        {
            if (source.Writes != 1)
            {
                return;
            }

            trace.Add("enter");
            block.Text = "Q";
            trace.Add("exit");
        };
        Exception? error = null;
        try
        {
            block.Inlines.Add(new Run());
        }
        catch (Exception exception)
        {
            error = exception;
        }

        return (block.Text, source.Value, new TextRange(block.ContentStart, block.ContentEnd).Text, source.Writes,
            string.Join("|", trace), ReferenceEquals(error, expected), ReferenceEquals(binding, BindingOperations.GetBindingExpression(block, TextBlock.TextProperty)));
    }

    /// <summary>Performs the requested action at the selected target notification.</summary>
    /// <param name="block">The target.</param>
    /// <param name="mode">The requested callback behavior.</param>
    /// <param name="events">The number of observed notifications.</param>
    /// <param name="expected">The original callback exception.</param>
    private static void ApplyBindingNotificationAction(TextBlock block, string mode, int events, Exception expected)
    {
        const int SecondEvent = 2;
        if ((events != 1 || !mode.StartsWith("one", StringComparison.Ordinal)) &&
            (events != SecondEvent || !mode.StartsWith("two", StringComparison.Ordinal)))
        {
            return;
        }

        if (mode.EndsWith("throw", StringComparison.Ordinal))
        {
            throw expected;
        }

        block.Text = "Z";
    }

    /// <summary>Completes queued binding updates on the current dispatcher.</summary>
    private static void PumpBindings() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));

    /// <summary>Records callback behavior while an empty hosted run is initialized.</summary>
    /// <param name="replace">Whether the callback assigns Text.</param>
    /// <param name="throws">Whether the callback throws.</param>
    /// <returns>The callback and final state.</returns>
    private static (string Events, int Count, string Text, string Range, bool ShellVisible, int Children, bool Error) CaptureEmptyInsertionCallback(bool replace, bool throws)
    {
        var block = new TextBlock();
        block.Measure(new(Extent, Extent));
        var position = block.ContentStart;
        var expected = new InvalidOperationException("empty callback");
        List<string> events = [];
        var shellVisible = false;
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) =>
        {
            events.Add(block.Text);
            if (events.Count != 1)
            {
                return;
            }

            shellVisible = block.Inlines.Count == 1 && block.Inlines.FirstInline is Run run && run.Text.Length == 0;
            if (replace)
            {
                block.Text = "Q";
            }

            if (!throws)
            {
                return;
            }

            throw expected;
        });
        Exception? caught = null;
        try
        {
            position.InsertTextInRun("X");
        }
        catch (Exception error)
        {
            caught = error;
        }

        return (string.Join("|", events), events.Count, block.Text, new TextRange(block.ContentStart, block.ContentEnd).Text,
            shellVisible, block.Inlines.Count, ReferenceEquals(caught, expected));
    }

    /// <summary>Records a measured host text projection and its reentrant callback.</summary>
    /// <param name="replace">Whether to assign a new host property value.</param>
    /// <param name="throws">Whether to throw the expected error.</param>
    /// <returns>The callback observations.</returns>
    private static (string Events, string RunText, string Range, string Text, bool Attached, bool Error, int Offset, bool EveryCallbackSeesCommit) CaptureProjectionCallback(bool replace, bool throws)
    {
        const int InsertedEndOffset = 3;
        var run = new Run("abc");
        var block = new TextBlock(run);
        block.Measure(new(Extent, Extent));
        var root = block.ContentStart;
        var position = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward)!;
        var expected = new InvalidOperationException("callback");
        List<string> events = [];
        var allCommitted = true;
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) =>
        {
            events.Add(block.Text);
            allCommitted &= run.Text == "aXbc" && new TextRange(root, root.DocumentEnd).Text == "aXbc" && root.GetOffsetToPosition(position) == InsertedEndOffset;
            if (events.Count != 1)
            {
                return;
            }

            if (replace)
            {
                block.Text = "Q";
            }

            if (!throws)
            {
                return;
            }

            throw expected;
        });
        Exception? caught = null;
        try
        {
            position.InsertTextInRun("X");
        }
        catch (Exception error)
        {
            caught = error;
        }

        return (string.Join("|", events), run.Text, new TextRange(root, root.DocumentEnd).Text, block.Text,
            ReferenceEquals(run.Parent, block), ReferenceEquals(caught, expected), root.GetOffsetToPosition(position), allCommitted);
    }

    /// <summary>Captures one physical insertion.</summary>
    /// <param name="layout">The inline topology.</param>
    /// <param name="offset">The symbol offset.</param>
    /// <param name="forward">The pointer gravity.</param>
    /// <param name="inserted">The inserted text.</param>
    /// <returns>The resulting text and anchors.</returns>
    private static (string Range, string Runs, int Backward, int Forward, string Text) CaptureInsert(string layout, int offset, bool forward, string inserted)
    {
        var block = MakeBlock(layout);
        var root = block.ContentStart;
        var position = root.GetPositionAtOffset(offset, forward ? LogicalDirection.Forward : LogicalDirection.Backward)!;
        var backward = root.GetPositionAtOffset(offset, LogicalDirection.Backward)!;
        var forwardPosition = root.GetPositionAtOffset(offset, LogicalDirection.Forward)!;
        position.InsertTextInRun(inserted);
        return (new TextRange(root, block.ContentEnd).Text, GetRunTexts(block), root.GetOffsetToPosition(backward), root.GetOffsetToPosition(forwardPosition), block.Text);
    }

    /// <summary>Captures an insertion and its nested physical inline identities.</summary>
    /// <param name="layout">The source topology.</param>
    /// <param name="offset">The symbol offset.</param>
    /// <param name="forward">The insertion gravity.</param>
    /// <returns>The topology and surviving positions.</returns>
    private static (string Tree, string Text, int Backward, int Forward) CaptureInlineInsertion(string layout, int offset, bool forward)
    {
        var block = MakeBlock(layout);
        var root = block.ContentStart;
        var position = root.GetPositionAtOffset(offset, forward ? LogicalDirection.Forward : LogicalDirection.Backward)!;
        var backward = root.GetPositionAtOffset(offset, LogicalDirection.Backward)!;
        var forwardPosition = root.GetPositionAtOffset(offset, LogicalDirection.Forward)!;
        position.InsertTextInRun("X");
        return (DescribeInlines(block.Inlines), new TextRange(root, block.ContentEnd).Text, root.GetOffsetToPosition(backward), root.GetOffsetToPosition(forwardPosition));
    }

    /// <summary>Captures host insertion positions at every symbol boundary.</summary>
    /// <param name="layout">The physical host topology.</param>
    /// <returns>The forward, backward, and legality observations.</returns>
    private static List<(int Forward, int Backward, bool Legal)> CaptureLineBreakCarets(string layout)
    {
        var block = MakeBlock(layout);
        var root = block.ContentStart;
        var length = root.GetOffsetToPosition(block.ContentEnd);
        List<(int Forward, int Backward, bool Legal)> rows = [];
        for (var offset = 0; offset <= length; offset++)
        {
            var position = root.GetPositionAtOffset(offset)!;
            rows.Add((root.GetOffsetToPosition(position.GetInsertionPosition(LogicalDirection.Forward)),
                root.GetOffsetToPosition(position.GetInsertionPosition(LogicalDirection.Backward)), position.IsAtInsertionPosition));
        }

        return rows;
    }

    /// <summary>Describes physical inline identities and their text.</summary>
    /// <param name="inlines">The collection.</param>
    /// <returns>The ordered inline topology.</returns>
    private static string DescribeInlines(InlineCollection inlines)
    {
        List<string> elements = [];
        foreach (var inline in inlines)
        {
            elements.Add(inline switch
            {
                Run run => $"Run({run.Text})",
                Span span => $"Span({DescribeInlines(span.Inlines)})",
                _ => inline.GetType().Name,
            });
        }

        return string.Join("|", elements);
    }

    /// <summary>Captures text-property notification timing after layout.</summary>
    /// <param name="layout">The host layout.</param>
    /// <param name="measured">Whether to activate layout.</param>
    /// <returns>The property, callback, and range text.</returns>
    private static (string Text, string Events, string Range) CaptureProjection(string layout, bool measured)
    {
        var block = MakeBlock(layout);
        if (measured)
        {
            block.Measure(new(Extent, Extent));
        }

        List<string> events = [];
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) => events.Add(block.Text));
        var position = layout == EmptyLayout ? block.ContentStart : ((Run)block.Inlines.FirstInline).ContentStart.GetPositionAtOffset(1)!;
        position.InsertTextInRun("X");
        return (block.Text, string.Join("|", events), new TextRange(block.ContentStart, block.ContentEnd).Text);
    }

    /// <summary>Reads the physical run text without flattening structural line breaks.</summary>
    /// <param name="block">The host.</param>
    /// <returns>The joined run contents.</returns>
    private static string GetRunTexts(TextBlock block)
    {
        List<string> texts = [];
        foreach (var inline in block.Inlines)
        {
            if (inline is Run run)
            {
                texts.Add(run.Text);
            }
            else if (inline is Span span && span.Inlines.FirstInline is Run child)
            {
                texts.Add(child.Text);
            }
        }

        return string.Join("|", texts);
    }

    /// <summary>Creates a native inline topology.</summary>
    /// <param name="layout">The selected topology.</param>
    /// <returns>The host.</returns>
    private static TextBlock MakeBlock(string layout)
    {
        if (layout == SimpleLayout)
        {
            return new TextBlock { Text = "abc" };
        }

        var block = new TextBlock();
        if (layout is "breaks" or "break-span" or "break-ui" or "nested-breaks" or "run-breaks")
        {
            CreateBreakLayout(block, layout);
            return block;
        }

        CreateBasicLayout(block, layout);
        return block;
    }

    /// <summary>Populates a basic host topology.</summary>
    /// <param name="block">The target host.</param>
    /// <param name="layout">The selected topology.</param>
    private static void CreateBasicLayout(TextBlock block, string layout)
    {
        if (layout == "break")
        {
            block.Inlines.Add(new LineBreak());
            return;
        }

        if (layout == "two")
        {
            block.Inlines.Add(new Run("a"));
            block.Inlines.Add(new Run("b"));
            return;
        }

        if (layout == EmptyLayout)
        {
            return;
        }

        var run = new Run("abc");
        block.Inlines.Add(layout == "span" ? new Span(run) : run);
        if (layout != "mixed")
        {
            return;
        }

        block.Inlines.Add(new LineBreak());
        block.Inlines.Add(new Run("d"));
    }

    /// <summary>Creates the requested line break test topology.</summary>
    /// <param name="block">The host.</param>
    /// <param name="layout">The topology name.</param>
    private static void CreateBreakLayout(TextBlock block, string layout)
    {
        var nested = layout == "nested-breaks" ? new Span() : null;
        var inlines = nested?.Inlines ?? block.Inlines;
        if (layout == "run-breaks")
        {
            inlines.Add(new Run("a"));
        }

        inlines.Add(new LineBreak());
        if (layout == "break-span")
        {
            inlines.Add(new Span());
        }
        else if (layout == "break-ui")
        {
            inlines.Add(new InlineUIContainer(new Button()));
        }
        else
        {
            inlines.Add(new LineBreak());
        }

        if (nested is null)
        {
            return;
        }

        block.Inlines.Add(nested);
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

    /// <summary>Tracks native binding source assignments.</summary>
    private sealed class BindingSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the count of source writes.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets an optional callback for source writes.</summary>
        public Action? OnWrite { get; set; }

        /// <summary>Gets or sets the bound value.</summary>
        public string Value
        {
            get => field;
            set
            {
                Writes++;
                field = value;
                OnWrite?.Invoke();
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = "abc";
    }
}
