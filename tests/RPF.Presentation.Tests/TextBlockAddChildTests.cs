// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks TextBlock's native IAddChild contract and text transitions.</summary>
[NotInParallel]
public sealed class TextBlockAddChildTests
{
    /// <summary>The starting text for transition scenarios.</summary>
    private const string InitialText = "start";

    /// <summary>The text added as a child.</summary>
    private const string ChildText = "child";

    /// <summary>The number of accepted children.</summary>
    private const int ChildCount = 4;

    /// <summary>The viewport used for measurement.</summary>
    private static readonly Size Viewport = new(500, 500);

#if !NATIVE_WPF
    /// <summary>The text service restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the process text service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>Exposes the parser contract through interface dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplementsAddChildInterface()
    {
        await Assert.That(typeof(IAddChild).IsAssignableFrom(typeof(TextBlock))).IsTrue();
    }

    /// <summary>Rejects null and unsupported children without changing content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidArgumentsLeaveContentUntouched()
    {
        var result = await OnThread(static () =>
        {
            var block = new TextBlock { Text = "kept" };
            var parser = (IAddChild)block;
            var nullChild = CaptureFailure(() => parser.AddChild(null!));
            var nullText = CaptureFailure(() => parser.AddText(null!));
            object[] values = ["text", string.Empty, 0, new object(), new Paragraph()];
            List<(Type? Type, string? Parameter)> wrong = [];
            foreach (var value in values)
            {
                wrong.Add(CaptureFailure(() => parser.AddChild(value)));
            }

            return (nullChild, nullText, wrong, block.Text, block.Inlines.Count);
        });
        await Assert.That(result.nullChild.Type).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That(result.nullChild.Parameter).IsEqualTo("value");
        await Assert.That(result.nullText.Type).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That(result.nullText.Parameter).IsEqualTo("text");
        foreach (var failure in result.wrong)
        {
            await Assert.That(failure.Type).IsEqualTo(typeof(ArgumentException));
            await Assert.That(failure.Parameter).IsNull();
        }

        await Assert.That(result.Text).IsEqualTo("kept");
        await Assert.That(result.Count).IsEqualTo(1);
    }

    /// <summary>Appends simple text and preserves the distinction after adding complex content.</summary>
    /// <param name="warm">Whether the inline collection is obtained first.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SimpleAndComplexTextFollowNativeTransitions(bool warm)
    {
        var result = await OnThread(() =>
        {
            var block = new TextBlock { Text = InitialText };
            if (warm)
            {
                _ = block.Inlines;
            }

            var parser = (IAddChild)block;
            List<string> events = [];
            DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) => events.Add(block.Text));
            parser.AddText(string.Empty);
            parser.AddText("one");
            parser.AddText("two");
            parser.AddChild(new Run("three"));
            parser.AddText("four");
            var beforeMeasure = block.Text;
            var inlines = Describe(block);
            block.Measure(Viewport);
            return (beforeMeasure, block.Text, inlines, events.ToArray());
        });
        await Assert.That(result.beforeMeasure).IsEqualTo("startonetwo");
        await Assert.That(result.Text).IsEqualTo("startonetwo");
        await Assert.That(result.inlines).IsEqualTo("Run:startonetwo|Run:three|Run:four");
        await Assert.That(string.Join("|", result.Item4)).IsEqualTo("startone|startonetwo");
    }

    /// <summary>Projects subsequent additions once measurement has activated the text container.</summary>
    /// <param name="kind">The content added before the trailing text.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("run")]
    [Arguments("ui")]
    [Arguments("break")]
    [Arguments("text")]
    public async Task MeasurementBeforeAdditionActivatesProjection(string kind)
    {
        var result = await OnThread(() =>
        {
            var block = new TextBlock { Text = InitialText };
            block.Measure(Viewport);
            var parser = (IAddChild)block;
            if (kind == "run")
            {
                parser.AddChild(new Run(ChildText));
            }
            else if (kind == "ui")
            {
                parser.AddChild(new Button());
            }
            else if (kind == "break")
            {
                parser.AddChild(new LineBreak());
            }
            else
            {
                parser.AddText(ChildText);
            }

            var beforeTail = block.Text;
            parser.AddText("tail");
            return (beforeTail, block.Text, Describe(block));
        });
        var inserted = kind switch
        {
            "ui" => " ",
            "break" => Environment.NewLine,
            _ => ChildText,
        };
        var expectedInlines = kind switch
        {
            "run" => "Run:start|Run:child|Run:tail",
            "ui" => "Run:start|InlineUIContainer|Run:tail",
            "break" => "Run:start|LineBreak|Run:tail",
            _ => "Run:startchildtail",
        };
        await Assert.That(result.beforeTail).IsEqualTo($"{InitialText}{inserted}");
        await Assert.That(result.Text).IsEqualTo($"{InitialText}{inserted}tail");
        await Assert.That(result.Item3).IsEqualTo(expectedInlines);
    }

    /// <summary>Preserves inline identity and wraps UI children with correct parents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InlineAndUiChildrenKeepTheirIdentityAndParents()
    {
        var result = await OnThread(static () =>
        {
            var block = new TextBlock();
            var parser = (IAddChild)block;
            var run = new Run("run");
            var lineBreak = new LineBreak();
            var span = new Span(new Run("nested"));
            var child = new Button();
            parser.AddChild(run);
            parser.AddChild(lineBreak);
            parser.AddChild(span);
            parser.AddChild(child);
            var first = block.Inlines.FirstInline;
            var second = first?.NextInline;
            var third = second?.NextInline;
            var container = (InlineUIContainer)third!.NextInline!;
            return (block.Inlines.Count, ReferenceEquals(first, run), ReferenceEquals(second, lineBreak),
                ReferenceEquals(third, span), ReferenceEquals(run.Parent, block), ReferenceEquals(lineBreak.Parent, block),
                ReferenceEquals(span.Parent, block), ReferenceEquals(container.Parent, block),
                ReferenceEquals(container.Child, child), ReferenceEquals(child.Parent, container), block.Text);
        });
        await Assert.That(result.Count).IsEqualTo(ChildCount);
        await Assert.That(result.Item2 && result.Item3 && result.Item4 && result.Item5 && result.Item6 && result.Item7 && result.Item8 && result.Item9 && result.Item10).IsTrue();
        await Assert.That(result.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Allows a Text change callback to reenter through AddText or AddChild.</summary>
    /// <param name="warm">Whether the inline collection is obtained first.</param>
    /// <param name="addChild">Whether the callback adds a Run rather than text.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task TextChangeCallbackCanReenter(bool warm, bool addChild)
    {
        var result = await OnThread(() =>
        {
            var block = new TextBlock { Text = "a" };
            if (warm)
            {
                _ = block.Inlines;
            }

            var parser = (IAddChild)block;
            List<string> events = [];
            var entered = false;
            DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, (_, _) =>
            {
                events.Add($"seen:{block.Text}");
                if (entered)
                {
                    return;
                }

                entered = true;
                if (addChild)
                {
                    parser.AddChild(new Run("inner"));
                }
                else
                {
                    parser.AddText("inner");
                }

                events.Add($"nested:{block.Text}");
            });
            parser.AddText("outer");
            var text = block.Text;
            var inlines = Describe(block);
            block.Measure(Viewport);
            return (text, block.Text, inlines, string.Join("|", events));
        });
        await Assert.That(result.text).IsEqualTo(addChild ? "aouter" : "aouterinner");
        await Assert.That(result.Text).IsEqualTo(result.text);
        await Assert.That(result.inlines).IsEqualTo(addChild ? "Run:aouter|Run:inner" : "Run:aouterinner");
        await Assert.That(result.Item4).IsEqualTo(addChild ? "seen:aouter|nested:aouter" : "seen:aouter|seen:aouterinner|nested:aouterinner");
    }

    /// <summary>Captures an exception type and argument name.</summary>
    /// <param name="action">The operation to try.</param>
    /// <returns>The exception details, if any.</returns>
    private static (Type? Type, string? Parameter) CaptureFailure(Action action)
    {
        try
        {
            action();
            return (null, null);
        }
        catch (Exception exception)
        {
            return (exception.GetType(), (exception as ArgumentException)?.ParamName);
        }
    }

    /// <summary>Describes the inline types and run text.</summary>
    /// <param name="block">The observed block.</param>
    /// <returns>The inline description.</returns>
    private static string Describe(TextBlock block)
    {
        List<string> descriptions = [];
        foreach (var inline in block.Inlines)
        {
            descriptions.Add(inline is Run run ? $"Run:{run.Text}" : inline.GetType().Name);
        }

        return string.Join("|", descriptions);
    }

    /// <summary>Runs a synchronous scenario on an STA thread when available.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The result task.</returns>
    private static Task<T> OnThread<T>(Func<T> action)
    {
        TaskCompletionSource<T> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new(() =>
        {
            try
            {
                completion.SetResult(action());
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
