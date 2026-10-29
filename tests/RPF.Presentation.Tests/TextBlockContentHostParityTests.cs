// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit WPF content-host dispatch, traversal and accepted layout geometry.</summary>
[NotInParallel]
public sealed partial class TextBlockContentHostParityTests
{
    /// <summary>The deterministic em and glyph advance.</summary>
    private const double Em = 10;

    /// <summary>The ordinary test viewport.</summary>
    private const double Extent = 200;

    /// <summary>The preceding registered backend.</summary>
    private ITextMeasurer? _previous;

    /// <summary>The deterministic backend, with optional reentrant query callbacks.</summary>
    private Measurer _measurer = null!;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        _measurer = new();
        TextServices.Measurer = _measurer;
    }

    /// <summary>Restores process text services.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Preserves the protected extension points and explicit interface surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitInterfaceDispatchUsesEveryProtectedVirtualHook()
    {
        var target = new HookHost();
        IContentHost host = target;
        var child = new Run();
        var visual = new UIElement();
        var point = new Point(1, 1);
        await Assert.That(host.InputHitTest(point)).IsSameReferenceAs(target.Result);
        await Assert.That(target.Point).IsEqualTo(point);
        await Assert.That(host.GetRectangles(child)).IsSameReferenceAs(target.Rectangles);
        await Assert.That(target.Content).IsSameReferenceAs(child);
        using var elements = host.HostedElements;
        await Assert.That(elements.MoveNext()).IsTrue();
        await Assert.That(elements.Current).IsSameReferenceAs(target.Result);
        host.OnChildDesiredSizeChanged(visual);
        await Assert.That(target.Child).IsSameReferenceAs(visual);
        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (var name in new[] { "InputHitTestCore", "GetRectanglesCore", "get_HostedElementsCore", "OnChildDesiredSizeChangedCore" })
        {
            var method = typeof(TextBlock).GetMethod(name, Flags)!;
            await Assert.That(method.IsFamily && method.IsVirtual && !method.IsFinal).IsTrue();
        }
    }

    /// <summary>Queries never manufacture layout for unmeasured, dirty or foreign content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptySimpleAndInvalidLayoutRetainWpfFallbacks()
    {
        var run = new Run("A");
        var target = new TextBlock(run) { FontSize = Em };
        IContentHost host = target;
        await Assert.That(host.InputHitTest(default)).IsSameReferenceAs(target);
        await Assert.That(host.GetRectangles(run).Count).IsEqualTo(0);
        await Assert.That(() => host.GetRectangles(null!)).Throws<ArgumentNullException>();
        Layout(target);
        await Assert.That(host.GetRectangles(new Run("foreign")).Count).IsEqualTo(0);
        run.Text = "AB";
        await Assert.That(host.GetRectangles(run).Count).IsEqualTo(0);
        await Assert.That(host.InputHitTest(new(1, 1))).IsSameReferenceAs(target);
        IContentHost simple = new TextBlock { Text = "plain", FontSize = Em };
        using var elements = simple.HostedElements;
        await Assert.That(elements.MoveNext()).IsFalse();
        var empty = new TextBlock { FontSize = Em };
        Layout(empty);
        await Assert.That(((IContentHost)empty).InputHitTest(default)).IsSameReferenceAs(empty);
        await Assert.That(((IContentHost)empty).GetRectangles(new Run()).Count).IsEqualTo(0);
    }

    /// <summary>Equal style coalescing preserves leaf and enclosing scope geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoalescedNestedRunsKeepDistinctHitTargetsAndBounds()
    {
        const int SecondRunLength = 2;
        const int CombinedLength = 3;
        var first = new Run("A");
        var second = new Run("BC");
        var span = new Span(first);
        span.Inlines.Add(second);
        var target = new TextBlock(span) { FontSize = Em, Padding = new(Em) };
        Layout(target);
        IContentHost host = target;
        await Assert.That(host.InputHitTest(new(Em + 1, Em + 1))).IsSameReferenceAs(first);
        await Assert.That(host.InputHitTest(new((Em * SecondRunLength) + 1, Em + 1))).IsSameReferenceAs(second);
        await Assert.That(host.InputHitTest(default)).IsSameReferenceAs(target);
        await AssertSingleBounds(host, first, new(Em, Em, Em, Em));
        await AssertSingleBounds(host, second, new(Em * SecondRunLength, Em, Em * SecondRunLength, Em));
        await AssertSingleBounds(host, span, new(Em, Em, Em * CombinedLength, Em));
    }

    /// <summary>Nested content and embedded objects are enumerated in physical document order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedElementsIncludeEmptyScopesAndEmbeddedRootWithoutVisualDescendants()
    {
        var run = new Run();
        var nested = new Span(run);
        var child = new Border { Child = new Button() };
        var container = new InlineUIContainer(child);
        var outer = new Span(nested);
        outer.Inlines.Add(container);
        var target = new TextBlock(outer);
        var expected = new IInputElement[] { outer, nested, run, container, child };
        using var elements = ((IContentHost)target).HostedElements;
        foreach (var element in expected)
        {
            await Assert.That(elements.MoveNext()).IsTrue();
            await Assert.That(elements.Current).IsSameReferenceAs(element);
        }

        await Assert.That(elements.MoveNext()).IsFalse();
        await Assert.That(elements.MoveNext()).IsFalse();
        await Assert.That(() => ((IEnumerator)elements).Reset()).Throws<NotImplementedException>();
        elements.Dispose();
        await Assert.That(() => elements.MoveNext()).Throws<ObjectDisposedException>();
        await Assert.That(() => elements.Current).Throws<InvalidOperationException>();
    }

    /// <summary>Measures and arranges the same test viewport.</summary>
    /// <param name="target">The host.</param>
    /// <param name="width">The available width.</param>
    private static void Layout(TextBlock target, double width = Extent)
    {
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, Extent));
    }

    /// <summary>Asserts a single continuous range rectangle using TUnit.</summary>
    /// <param name="host">The current content host.</param>
    /// <param name="child">The queried scope.</param>
    /// <param name="expected">The exact expected rectangle.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSingleBounds(IContentHost host, ContentElement child, Rect expected)
    {
        var rectangles = host.GetRectangles(child);
        await Assert.That(rectangles.Count).IsEqualTo(1);
        await Assert.That(rectangles[0]).IsEqualTo(expected);
    }

    /// <summary>Provides deterministic uniform glyph measurements.</summary>
    private sealed class Measurer : ITextShaper, RPF.Media.ITextBaselineProvider
    {
        /// <summary>Gets or sets the next shaping callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize;

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            List<TextCluster> result = [];
            var enumerator = System.Globalization.StringInfo.GetTextElementEnumerator(text);
            while (enumerator.MoveNext())
            {
                var index = enumerator.ElementIndex;
                var length = enumerator.GetTextElement().Length;
                var rtl = text[index] is >= '\u0590' and <= '\u05FF';
                var x = rtl ? (text.Length - index - length) * fontSize : index * fontSize;
                result.Add(new(index, length, x, length * fontSize, rtl));
            }

            return result;
        }
    }

    /// <summary>Observes explicit dispatch through all native extension points.</summary>
    private sealed class HookHost : TextBlock
    {
        /// <summary>Gets the returned input object.</summary>
        internal Run Result { get; } = new();

        /// <summary>Gets the returned rectangle collection.</summary>
        internal ReadOnlyCollection<Rect> Rectangles { get; } = Array.AsReadOnly(new[] { new Rect(1, 1, 1, 1) });

        /// <summary>Gets the last queried point.</summary>
        internal Point Point { get; private set; }

        /// <summary>Gets the last queried content.</summary>
        internal ContentElement? Content { get; private set; }

        /// <summary>Gets the last notified visual.</summary>
        internal UIElement? Child { get; private set; }

        /// <inheritdoc/>
        protected override IEnumerator<IInputElement> HostedElementsCore => ((IEnumerable<IInputElement>)new[] { Result }).GetEnumerator();

        /// <inheritdoc/>
        protected override IInputElement InputHitTestCore(Point point)
        {
            Point = point;
            return Result;
        }

        /// <inheritdoc/>
        protected override ReadOnlyCollection<Rect> GetRectanglesCore(ContentElement child)
        {
            Content = child;
            return Rectangles;
        }

        /// <inheritdoc/>
        protected override void OnChildDesiredSizeChangedCore(UIElement child) => Child = child;
    }
}
