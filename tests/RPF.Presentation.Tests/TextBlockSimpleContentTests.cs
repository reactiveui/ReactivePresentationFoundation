// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native simple-text and inline-document transitions.</summary>
public sealed class TextBlockSimpleContentTests
{
    /// <summary>First appended text.</summary>
    private const string FirstText = "first";

    /// <summary>Second appended text.</summary>
    private const string SecondText = "second";

    /// <summary>Number of separate appended runs.</summary>
    private const int PairCount = 2;

    /// <summary>Adding strings to simple content combines them until a document is observed.</summary>
    /// <param name="useList">Whether to use the nongeneric collection interface.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StringAddCombinesSimpleContent(bool useList)
    {
        var (firstText, secondText, count, runText, firstIndex, secondIndex) = await RunOnSta(() =>
        {
            var target = new TextBlock();
            IList list = target.Inlines;
            var firstIndex = -1;
            var secondIndex = -1;
            if (useList)
            {
                firstIndex = list.Add(FirstText);
            }
            else
            {
                target.Inlines.Add(FirstText);
            }

            var firstText = target.Text;
            if (useList)
            {
                secondIndex = list.Add(SecondText);
            }
            else
            {
                target.Inlines.Add(SecondText);
            }

            var secondText = target.Text;
            var runs = CollectRuns(target);
            var runText = runs[0].Text;
            var count = runs.Count;
            return (firstText, secondText, count, runText, firstIndex, secondIndex);
        });
        await Assert.That(firstText).IsEqualTo(FirstText);
        await Assert.That(secondText).IsEqualTo("firstsecond");
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(runText).IsEqualTo("firstsecond");
        await Assert.That(firstIndex).IsEqualTo(useList ? 0 : -1);
        await Assert.That(secondIndex).IsEqualTo(useList ? 0 : -1);
    }

    /// <summary>Distinguishes simple content from the document created by observation or mutation.</summary>
    /// <param name="mode">The operation performed before appending strings.</param>
    /// <param name="before">The initial cached text.</param>
    /// <param name="first">The cached text after the first addition.</param>
    /// <param name="second">The cached text after the second addition.</param>
    /// <param name="runTexts">The resulting run texts.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("fresh", "", "a", "ab", "ab")]
    [Arguments("access", "", "a", "ab", "ab")]
    [Arguments("clear", "", "", "", "a/b")]
    [Arguments("text", "seed", "seeda", "seedab", "seedab")]
    [Arguments("text-access", "seed", "seeda", "seedab", "seedab")]
    [Arguments("text-clear", "seed", "seed", "seed", "a/b")]
    [Arguments("run-remove", "", "", "", "a/b")]
    [Arguments("run-clear", "", "", "", "a/b")]
    [Arguments("run-reassign", "seed", "seed", "seed", "seed/a/b")]
    public async Task EarlierOperationsDetermineStringAppendMode(string mode, string before, string first, string second, string runTexts)
    {
        var (actualBefore, actualFirst, actualSecond, actualRuns) = await RunOnSta(() =>
        {
            var target = new TextBlock();
            if (mode.StartsWith("text", StringComparison.Ordinal))
            {
                target.Text = "seed";
            }

            if (mode is "access" or "text-access")
            {
                _ = target.Inlines;
            }

            if (mode is "clear" or "text-clear")
            {
                target.Inlines.Clear();
            }

            if (mode.StartsWith("run", StringComparison.Ordinal))
            {
                var run = new Run("r");
                target.Inlines.Add(run);
                if (mode == "run-remove")
                {
                    _ = target.Inlines.Remove(run);
                }
                else if (mode == "run-clear")
                {
                    target.Inlines.Clear();
                }
                else
                {
                    target.Text = "seed";
                }
            }

            var actualBefore = target.Text;
            target.Inlines.Add("a");
            var actualFirst = target.Text;
            target.Inlines.Add("b");
            var actualSecond = target.Text;
            var actualRuns = RunTexts(CollectRuns(target));
            return (actualBefore, actualFirst, actualSecond, actualRuns);
        });
        await Assert.That(actualBefore).IsEqualTo(before);
        await Assert.That(actualFirst).IsEqualTo(first);
        await Assert.That(actualSecond).IsEqualTo(second);
        await Assert.That(actualRuns).IsEqualTo(runTexts);
    }

    /// <summary>Collection observation materializes a document, retaining the first run when one exists.</summary>
    /// <param name="mode">The observation and its position relative to the first addition.</param>
    /// <param name="firstText">The first reported text.</param>
    /// <param name="secondText">The second reported text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("count", "", "")]
    [Arguments(FirstText, "", "")]
    [Arguments("enumerate", "", "")]
    [Arguments("syncroot", "", "")]
    [Arguments("index-wrong", "", "")]
    [Arguments("range-empty", "", "")]
    [Arguments("after-first-count", "a", "a")]
    [Arguments("after-first-first", "a", "a")]
    public async Task ObservingInlinesMaterializesSeparateRuns(string mode, string firstText, string secondText)
    {
        var (first, second, count, retained, runTexts) = await RunOnSta(() =>
        {
            var target = new TextBlock();
            ObserveBeforeAdding(target, mode);

            target.Inlines.Add("a");
            var first = target.Text;
            Run? original = null;
            if (mode == "after-first-count")
            {
                _ = target.Inlines.Count;
            }
            else if (mode == "after-first-first")
            {
                original = (Run?)target.Inlines.FirstInline;
            }

            target.Inlines.Add("b");
            var second = target.Text;
            var runs = CollectRuns(target);
            var retained = original is not null && runs.Contains(original);
            var runTexts = RunTexts(runs);
            var count = runs.Count;
            return (first, second, count, retained, runTexts);
        });
        await Assert.That(first).IsEqualTo(firstText);
        await Assert.That(second).IsEqualTo(secondText);
        await Assert.That(count).IsEqualTo(PairCount);
        await Assert.That(runTexts).IsEqualTo("a/b");
        await Assert.That(retained).IsEqualTo(mode == "after-first-first");
    }

    /// <summary>An explicit Run transitions the block to document mode without refreshing cached Text.</summary>
    /// <param name="runFirst">Whether the explicit run precedes the string.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitRunPreservesTheCachedText(bool runFirst)
    {
        var (first, second) = await RunOnSta(() =>
        {
            var target = new TextBlock();
            var run = new Run("run");
            if (runFirst)
            {
                target.Inlines.Add(run);
            }
            else
            {
                target.Inlines.Add(FirstText);
            }

            var first = target.Text;
            if (runFirst)
            {
                target.Inlines.Add(SecondText);
            }
            else
            {
                target.Inlines.Add(run);
            }

            var second = target.Text;
            return (first, second);
        });
        await Assert.That(first).IsEqualTo(runFirst ? string.Empty : FirstText);
        await Assert.That(second).IsEqualTo(first);
    }

    /// <summary>Invalid or absent siblings leave simple content unmaterialized.</summary>
    /// <param name="operation">The collection operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("remove")]
    [Arguments("before")]
    [Arguments("after")]
    public async Task UnattachedSiblingOperationsPreserveSimpleContent(string operation)
    {
        var (exceptionType, removed, text, count) = await RunOnSta(() =>
        {
            TextBlock target = new();
            Run foreign = new("foreign");
            Type? exceptionType = null;
            var removed = false;
            try
            {
                if (operation == "remove")
                {
                    removed = target.Inlines.Remove(foreign);
                }
                else if (operation == "before")
                {
                    target.Inlines.InsertBefore(foreign, new Run("new"));
                }
                else
                {
                    target.Inlines.InsertAfter(foreign, new Run("new"));
                }
            }
            catch (InvalidOperationException exception)
            {
                exceptionType = exception.GetType();
            }

            target.Inlines.Add("a");
            target.Inlines.Add("b");
            var text = target.Text;
            return (exceptionType, removed, text, target.Inlines.Count);
        });
        await Assert.That(exceptionType).IsEqualTo(operation == "remove" ? null : typeof(InvalidOperationException));
        await Assert.That(removed).IsFalse();
        await Assert.That(text).IsEqualTo("ab");
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Whitespace assigned after a document exists follows a different collection path.</summary>
    /// <param name="hasDocument">Whether an explicit run was added before assignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WhitespaceAssignmentRetainsItsNativeTransition(bool hasDocument)
    {
        var (count, text) = await RunOnSta(() =>
        {
            var target = new TextBlock();
            if (hasDocument)
            {
                target.Inlines.Add(new Run("changed"));
            }

            target.Text = " ";
            var count = target.Inlines.Count;
            target.Inlines.Add(new Run("initial"));
            var text = target.Text;
            return (count, text);
        });
        await Assert.That(count).IsEqualTo(hasDocument ? 0 : 1);
        await Assert.That(text).IsEqualTo(" ");
    }

    /// <summary>Publishes simple text changes in order, including a nested string addition.</summary>
    /// <param name="mode">The observation or reentry applied to the scenario.</param>
    /// <param name="expectedEvents">The native callback sequence.</param>
    /// <param name="expectedText">The cached text following both additions.</param>
    /// <param name="expectedRuns">The physical runs after materialization.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("normal", ">a:text=a|a>ab:text=ab", "ab", "ab")]
    [Arguments("observe", "", null, "a/b")]
    [Arguments("reenter", ">a:text=a|a>ax:text=ax|reentered:text=ax|ax>axb:text=axb", "axb", "axb")]
    public async Task TextCallbacksReportSimpleAndReentrantAdditions(string mode, string expectedEvents, string? expectedText, string expectedRuns)
    {
        var (events, text, runs) = await RunOnSta(() =>
        {
            var target = new CallbackBlock();
            if (mode == "observe")
            {
                _ = target.Inlines.Count;
            }

            target.Reenter = mode == "reenter";
            target.Inlines.Add("a");
            target.Inlines.Add("b");
            var text = target.Text;
            var runs = RunTexts(CollectRuns(target));
            var events = string.Join("|", target.Events);
            return (events, text, runs);
        });
        await Assert.That(events).IsEqualTo(expectedEvents);
        await Assert.That(text).IsEqualTo(expectedText);
        await Assert.That(runs).IsEqualTo(expectedRuns);
    }

    /// <summary>Executes the WPF scenario on an STA thread when available.</summary>
    /// <param name="scenario">The scenario and its assertions.</param>
    /// <typeparam name="T">The captured scenario result.</typeparam>
    /// <returns>A task representing the scenario.</returns>
    private static Task<T> RunOnSta<T>(Func<T> scenario)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(scenario());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>Collects run objects without changing their order.</summary>
    /// <param name="target">The observed block.</param>
    /// <returns>The run objects.</returns>
    private static List<Run> CollectRuns(TextBlock target)
    {
        var runs = new List<Run>();
        foreach (var inline in target.Inlines)
        {
            if (inline is Run run)
            {
                runs.Add(run);
            }
        }

        return runs;
    }

    /// <summary>Combines the observed run texts in order.</summary>
    /// <param name="runs">The observed runs.</param>
    /// <returns>The slash-separated text.</returns>
    private static string RunTexts(List<Run> runs)
    {
        var texts = new List<string>();
        foreach (var run in runs)
        {
            texts.Add(run.Text);
        }

        return string.Join("/", texts);
    }

    /// <summary>Exercises one operation before appending content.</summary>
    /// <param name="target">The text block to observe.</param>
    /// <param name="mode">The operation to perform.</param>
    private static void ObserveBeforeAdding(TextBlock target, string mode)
    {
        if (mode == "count")
        {
            _ = target.Inlines.Count;
        }
        else if (mode == FirstText)
        {
            _ = target.Inlines.FirstInline;
        }
        else if (mode == "enumerate")
        {
            foreach (var inline in target.Inlines)
            {
                _ = inline;
            }
        }
        else if (mode == "syncroot")
        {
            _ = ((ICollection)target.Inlines).SyncRoot;
        }
        else if (mode == "index-wrong")
        {
            object unrelated = new();
            _ = ((IList)target.Inlines).IndexOf(unrelated);
        }
        else if (mode == "range-empty")
        {
            Inline[] empty = [];
            target.Inlines.AddRange(empty);
        }
    }

    /// <summary>A TextBlock with a callback that can reenter string addition once.</summary>
    private sealed class CallbackBlock : TextBlock
    {
        /// <summary>Installs the derived metadata callback.</summary>
        static CallbackBlock() => TextProperty.OverrideMetadata(typeof(CallbackBlock), new FrameworkPropertyMetadata(null, OnText));

        /// <summary>Gets the ordered callback observations.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets or sets whether the next callback adds nested content.</summary>
        internal bool Reenter { get; set; }

        /// <summary>Records the value and optionally performs a nested addition.</summary>
        /// <param name="sender">The observed block.</param>
        /// <param name="args">The change being published.</param>
        private static void OnText(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var target = (CallbackBlock)sender;
            target.Events.Add($"{args.OldValue}>{args.NewValue}:text={target.Text}");
            if (!target.Reenter)
            {
                return;
            }

            target.Reenter = false;
            target.Inlines.Add("x");
            target.Events.Add($"reentered:text={target.Text}");
        }
    }
}
