// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native first-measure boundary for plain-text projection of inline content.</summary>
[NotInParallel]
public sealed class TextBlockProjectionActivationTests
{
    /// <summary>Defines the independently stored original Text value.</summary>
    private const string InitialText = "original";

    /// <summary>Defines the run replacement used after the trigger.</summary>
    private const string ChangedText = "changed";

    /// <summary>Defines the finite measurement viewport.</summary>
    private static readonly Size Viewport = new(200, 100);

#if !NATIVE_WPF
    /// <summary>Stores the process text service restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;
#endif

    /// <summary>Gets the native trigger matrix for default and explicitly assigned Text.</summary>
    /// <returns>The trigger, initial-text and activation cases.</returns>
    public static IEnumerable<(string Trigger, bool ExplicitText, bool Active)> Triggers()
    {
        foreach (var explicitText in new[] { false, true })
        {
            // TextBlock.ContentStart and ContentEnd remain future compatibility work; the native probe covers that trigger.
            foreach (var trigger in new[] { "none", "text", "inlines", "binding-source", "serialize", "designer", "update-layout", "collapsed" })
            {
                yield return (trigger, explicitText, false);
            }

            foreach (var trigger in new[] { "measure", "zero", "infinite", "arrange", "parent-measure" })
            {
                yield return (trigger, explicitText, true);
            }
        }
    }

#if !NATIVE_WPF
    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the original process text service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>Preserves stored Text until an actual measure, then projects only subsequent edits.</summary>
    /// <param name="trigger">The operation performed before editing.</param>
    /// <param name="explicitText">Whether Text had an explicit original value.</param>
    /// <param name="active">Whether native WPF activates projection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Triggers))]
    public async Task MatchesNativeActivationBoundary(string trigger, bool explicitText, bool active)
    {
        var actual = await OnLayoutThread(() => CaptureTrigger(trigger, explicitText));
        var original = explicitText ? InitialText : string.Empty;
        var expected = active ? $"{original}|{original}|{ChangedText}b|{ChangedText}bx" : $"{original}|{original}|{original}|{original}";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Activates later inline creation when simple content was measured first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MeasuringBeforeComplexContentActivatesLaterEdits()
    {
        var actual = await OnLayoutThread(static () =>
        {
            TextBlock block = new() { Text = InitialText };
            block.Measure(Viewport);
            block.Inlines.Clear();
            var cleared = block.Text;
            block.Inlines.Add(new Run(ChangedText));
            return $"{cleared}|{block.Text}";
        });
        await Assert.That(actual).IsEqualTo($"|{ChangedText}");
    }

    /// <summary>Detaches a Text binding only when a measured inline edit replaces its value.</summary>
    /// <param name="measure">Whether the control is measured before the edit.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BindingFollowsTheSameActivationBoundary(bool measure)
    {
        var actual = await OnLayoutThread(() =>
        {
            TextBlock block = new();
            _ = BindingOperations.SetBinding(block, TextBlock.TextProperty, new Binding { Source = InitialText });
            var run = (Run)block.Inlines.FirstInline;
            if (measure)
            {
                block.Measure(Viewport);
            }

            run.Text = ChangedText;
            return $"{block.Text}|{BindingOperations.IsDataBound(block, TextBlock.TextProperty)}";
        });
        await Assert.That(actual).IsEqualTo(measure ? $"{ChangedText}|False" : $"{InitialText}|True");
    }

    /// <summary>Captures textual edits around one activation trigger.</summary>
    /// <param name="trigger">The operation performed before editing.</param>
    /// <param name="explicitText">Whether Text had an explicit value.</param>
    /// <returns>The stored Text values before and after the trigger and edits.</returns>
    private static string CaptureTrigger(string trigger, bool explicitText)
    {
        TextBlock block = new();
        if (explicitText)
        {
            block.Text = InitialText;
        }

        block.Inlines.Clear();
        Run run = new("a");
        block.Inlines.Add(run);
        block.Inlines.Add(new Run("b"));
        var before = block.Text;
        ApplyTrigger(block, trigger);
        var activated = block.Text;
        run.Text = ChangedText;
        var changed = block.Text;
        block.Inlines.Add(new Run("x"));
        return $"{before}|{activated}|{changed}|{block.Text}";
    }

    /// <summary>Performs an independent native-compatible projection trigger.</summary>
    /// <param name="block">The source control.</param>
    /// <param name="trigger">The trigger name.</param>
    private static void ApplyTrigger(TextBlock block, string trigger)
    {
        if (trigger == "measure")
        {
            block.Measure(Viewport);
            return;
        }

        if (trigger == "zero")
        {
            block.Measure(default);
            return;
        }

        if (trigger == "infinite")
        {
            block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            return;
        }

        if (trigger == "arrange")
        {
            block.Arrange(new(default(Point), Viewport));
            return;
        }

        if (trigger == "parent-measure")
        {
            StackPanel parent = new();
            _ = parent.Children.Add(block);
            parent.Measure(Viewport);
            return;
        }

        ApplyColdTrigger(block, trigger);
    }

    /// <summary>Performs an operation that does not initialize textual content notifications.</summary>
    /// <param name="block">The source control.</param>
    /// <param name="trigger">The trigger name.</param>
    private static void ApplyColdTrigger(TextBlock block, string trigger)
    {
        if (trigger == "text")
        {
            _ = block.Text;
            return;
        }

        if (trigger == "inlines")
        {
            _ = block.Inlines;
            return;
        }

        if (trigger == "binding-source")
        {
            _ = BindingOperations.SetBinding(new TextBlock(), TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = block });
            return;
        }

        if (trigger == "serialize")
        {
            Serialize(block);
            return;
        }

        if (trigger == "designer")
        {
            _ = block.ShouldSerializeText();
            return;
        }

        if (trigger == "update-layout")
        {
            block.UpdateLayout();
            return;
        }

        if (trigger != "collapsed")
        {
            return;
        }

        block.Visibility = Visibility.Collapsed;
        block.Measure(Viewport);
    }

    /// <summary>Serializes without measuring the source.</summary>
    /// <param name="block">The source control.</param>
    private static void Serialize(TextBlock block)
    {
#if NATIVE_WPF
        _ = System.Windows.Markup.XamlWriter.Save(block);
#else
        _ = System.Xaml.XamlServices.Save(block);
#endif
    }

    /// <summary>Runs geometry-dependent native operations on an STA thread.</summary>
    /// <typeparam name="T">The captured result.</typeparam>
    /// <param name="operation">The operation.</param>
    /// <returns>The result task.</returns>
    private static Task<T> OnLayoutThread<T>(Func<T> operation)
    {
        TaskCompletionSource<T> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new(() =>
        {
            try
            {
                completion.SetResult(operation());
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
}
