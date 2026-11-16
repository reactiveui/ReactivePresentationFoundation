// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies header presentation, expansion layout, and routed transitions.</summary>
[NotInParallel]
public sealed class HeaderedControlsTests
{
    /// <summary>The available layout extent.</summary>
    private const double Extent = 100;

    /// <summary>The header width.</summary>
    private const double HeaderWidth = 24;

    /// <summary>The header height.</summary>
    private const double HeaderHeight = 20;

    /// <summary>The content width.</summary>
    private const double ContentWidth = 40;

    /// <summary>The content height.</summary>
    private const double ContentHeight = 30;

    /// <summary>The number of retained default presenters.</summary>
    private const int PresenterCount = 2;

    /// <summary>The initial and two changed header states.</summary>
    private const int HeaderStateCount = 3;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic header text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the thread's previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>HasHeader publishes derived state and forbids external writes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderReplacementDetachesPreviousVisualAndPublishesReadOnlyState()
    {
        var first = new Border { Width = HeaderWidth, Height = HeaderHeight };
        var second = new Border();
        var control = new HeaderedContentControl();
        var states = new List<object?>();
        using var observation = control.ObserveValue(HeaderedContentControl.HasHeaderProperty).Subscribe(new Observer<object?>(states.Add));
        control.Header = first;
        control.Header = second;
        var secondParent = second.VisualParent;
        control.Header = null;
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(secondParent).IsNotNull();
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(control.HasHeader).IsFalse();
        await Assert.That(states.Count).IsEqualTo(HeaderStateCount);
        await Assert.That(() => control.SetValue(HeaderedContentControl.HasHeaderProperty, true)).Throws<InvalidOperationException>();
        await Assert.That(() => control.ClearValue(HeaderedContentControl.HasHeaderProperty)).Throws<InvalidOperationException>();
    }

    /// <summary>A selected header template receives the data and explicit templates take precedence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderTemplateSelectionAndExplicitTemplatePrecedence()
    {
        var selector = new HeaderSelector();
        var control = new GroupBox { Header = "heading", HeaderTemplateSelector = selector };
        control.Measure(new(Extent, Extent));
        var selected = (TextBlock)control.VisualChildren[0].VisualChildren[0];
        control.HeaderTemplate = new DataTemplate { Factory = static item => new TextBlock { Text = $"explicit {item}" } };
        control.Measure(new(Extent, Extent));
        var explicitHeader = (TextBlock)control.VisualChildren[0].VisualChildren[0];
        await Assert.That(selector.Container).IsSameReferenceAs(control);
        await Assert.That(selected.Text).IsEqualTo("selected heading");
        await Assert.That(explicitHeader.Text).IsEqualTo("explicit heading");
        await Assert.That(explicitHeader.DataContext).IsEqualTo("heading");
        await Assert.That(selected.VisualParent).IsNull();
    }

    /// <summary>Group boxes reserve border insets and place content below the header.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupBoxMeasuresAndArrangesHeaderAndContent()
    {
        const double ExpectedWidth = 56;
        const double ExpectedHeight = 58;
        const double Inset = 8;
        var box = new GroupBox
        {
            Header = new Border { Width = HeaderWidth, Height = HeaderHeight },
            Content = new Border { Width = ContentWidth, Height = ContentHeight },
        };
        box.Measure(new(Extent, Extent));
        box.Arrange(new(0, 0, box.DesiredSize.Width, box.DesiredSize.Height));
        await Assert.That(box.DesiredSize).IsEqualTo(new(ExpectedWidth, ExpectedHeight));
        await Assert.That(box.VisualChildren[0].Bounds).IsEqualTo(new(Inset, 0, HeaderWidth, HeaderHeight));
        await Assert.That(box.VisualChildren[1].Bounds).IsEqualTo(new(Inset, HeaderHeight, ContentWidth, ContentHeight));
    }

    /// <summary>Text formatting changes are reflected by the default header presentation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderFormatUpdatesDefaultPresentationAndTemplateArrangement()
    {
        var control = new HeaderedContentControl { Header = "value", HeaderStringFormat = "Header: {0}", Content = new Border { Height = ContentHeight } };
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));

        // As in WPF, the theme template stacks a presenter of the header above a presenter of the content.
        var panel = control.VisualChildren[0];
        var first = ThemeTemplateTree.FindDescendant<TextBlock>(panel.VisualChildren[0])!;
        var contentY = panel.VisualChildren[1].Bounds.Y;
        control.HeaderStringFormat = "Updated: {0}";
        control.UpdateLayout();
        var second = ThemeTemplateTree.FindDescendant<TextBlock>(panel.VisualChildren[0])!;
        control.Template = new ControlTemplate { Factory = static _ => new Border() };
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(first.Text).IsEqualTo("Header: value");
        await Assert.That(second.Text).IsEqualTo("Updated: value");
        await Assert.That(contentY).IsGreaterThan(0);
        await Assert.That(control.VisualChildren[0].Bounds.Width).IsEqualTo(Extent);
    }

    /// <summary>Expansion places content on the requested side and collapse removes its space.</summary>
    /// <param name="direction">The expansion direction.</param>
    /// <param name="contentX">The expected content X coordinate.</param>
    /// <param name="contentY">The expected content Y coordinate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ExpandDirection.Down, 0, HeaderHeight)]
    [Arguments(ExpandDirection.Up, 0, 0)]
    [Arguments(ExpandDirection.Left, 0, 0)]
    [Arguments(ExpandDirection.Right, 44, 0)]
    public async Task ExpansionDirectionChangesLayout(ExpandDirection direction, double contentX, double contentY)
    {
        const double Indicator = 20;
        var expander = new Expander
        {
            Header = new Border { Width = HeaderWidth, Height = HeaderHeight },
            Content = new Border { Width = ContentWidth, Height = ContentHeight },
            ExpandDirection = direction,
            IsExpanded = true,
        };
        expander.Measure(new(Extent, Extent));
        expander.Arrange(new(0, 0, expander.DesiredSize.Width, expander.DesiredSize.Height));
        var expandedSize = expander.DesiredSize;
        var horizontal = direction is ExpandDirection.Left or ExpandDirection.Right;
        var expected = horizontal ? new Size(HeaderWidth + Indicator + ContentWidth, ContentHeight) : new Size(HeaderWidth + Indicator, HeaderHeight + ContentHeight);
        var contentBounds = expander.VisualChildren[1].Bounds;
        expander.IsExpanded = false;
        expander.Measure(new(Extent, Extent));
        await Assert.That(expandedSize).IsEqualTo(expected);
        await Assert.That(contentBounds.X).IsEqualTo(contentX);
        await Assert.That(contentBounds.Y).IsEqualTo(contentY);
        await Assert.That(expander.DesiredSize).IsEqualTo(new(HeaderWidth + Indicator, HeaderHeight));
    }

    /// <summary>Collapsed presentation retains inherited bindings and the user's child visibility.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsePreservesContentAncestryBindingsAndVisibility()
    {
        var child = new TextBlock { Visibility = Visibility.Hidden };
        _ = child.SetBinding(TextBlock.TextProperty, new Binding("."));
        var expander = new Expander { Content = child, DataContext = "first", IsExpanded = true };
        var originalParent = child.VisualParent;
        expander.IsExpanded = false;
        expander.DataContext = "second";
        var collapsedText = child.Text;
        expander.IsExpanded = true;
        await Assert.That(collapsedText).IsEqualTo("second");
        await Assert.That(child.VisualParent).IsSameReferenceAs(originalParent);
        await Assert.That(child.Visibility).IsEqualTo(Visibility.Hidden);
    }

    /// <summary>Collapsing content moves keyboard focus to its eligible expander during dispatcher processing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsingContentReleasesDescendantFocus()
    {
        var child = new TextBox();
        var expander = new Expander { Content = child, IsExpanded = true };
        bool focused;
        bool retainedBeforePump;
        bool focusWhileCollapsed;
        IInputElement? focusedAfterCollapse;
        try
        {
            focused = child.Focus();
            expander.IsExpanded = false;
            retainedBeforePump = ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, child);
            child.Dispatcher.Pump();
            focusedAfterCollapse = System.Windows.Input.Keyboard.FocusedElement;
            focusWhileCollapsed = child.Focus();
        }
        finally
        {
            _ = System.Windows.Input.Keyboard.Focus(null);
        }

        await Assert.That(focused).IsTrue();
        await Assert.That(retainedBeforePump).IsTrue();
        await Assert.That(focusedAfterCollapse).IsSameReferenceAs(expander);
        await Assert.That(focusWhileCollapsed).IsFalse();
    }

    /// <summary>Exact routed delegates bubble transitions and observe current visibility.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExpansionEventsUseRoutedEventHandlerAndBubbleOnce()
    {
        var expander = new Expander();
        var parent = new Border { Child = expander };
        var events = new List<RoutedEvent>();
        RoutedEventHandler handler = (_, e) => events.Add(e.RoutedEvent!);
        parent.AddHandler(Expander.ExpandedEvent, handler);
        parent.AddHandler(Expander.CollapsedEvent, handler);
        expander.IsExpanded = true;
        expander.IsExpanded = true;
        expander.IsExpanded = false;
        parent.RemoveHandler(Expander.ExpandedEvent, handler);
        expander.IsExpanded = true;
        await Assert.That(events.Count).IsEqualTo(PresenterCount);
        await Assert.That(events[0]).IsSameReferenceAs(Expander.ExpandedEvent);
        await Assert.That(events[1]).IsSameReferenceAs(Expander.CollapsedEvent);
    }

    /// <summary>Pointer and keyboard activation preserve the expanded-state binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderActivationKeepsTwoWayExpansionBinding()
    {
        const double HeaderPoint = 5;
        var source = new Expander();
        var target = new Expander { Header = new Border { Width = HeaderWidth, Height = HeaderHeight } };
        _ = target.SetBinding(Expander.IsExpandedProperty, new Binding(nameof(Expander.IsExpanded)) { Source = source });
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, Extent, Extent));
        target.DispatchPointerPressed(new(HeaderPoint, HeaderPoint));
        target.DispatchPointerReleased(new(HeaderPoint, HeaderPoint));
        var sourceAfterClick = source.IsExpanded;
        target.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Space) { RoutedEvent = UIElement.KeyDownEvent });
        var sourceAfterKey = source.IsExpanded;
        _ = System.Windows.Input.Keyboard.Focus(null);
        source.IsExpanded = true;
        await Assert.That(sourceAfterClick).IsTrue();
        await Assert.That(sourceAfterKey).IsFalse();
        await Assert.That(target.IsExpanded).IsTrue();
    }

    /// <summary>An explicit control template replaces the built-in header and content trees.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTemplateReplacesDefaultPresentationAndCanBeRemoved()
    {
        var header = new Border();
        var content = new Border();
        var control = new Expander { Header = header, Content = content, Template = new ControlTemplate { Factory = static _ => new Border() } };
        control.Measure(new(Extent, Extent));
        var templateChildCount = control.VisualChildren.Count;
        control.Template = null;
        control.Measure(new(Extent, Extent));
        await Assert.That(templateChildCount).IsEqualTo(1);
        await Assert.That(control.VisualChildren.Count).IsEqualTo(PresenterCount);
        await Assert.That(header.VisualParent).IsNotNull();
        await Assert.That(content.VisualParent).IsNotNull();
    }

    /// <summary>Selects a diagnostic header template.</summary>
    private sealed class HeaderSelector : DataTemplateSelector
    {
        /// <summary>Gets the container passed to the selector.</summary>
        internal DependencyObject? Container { get; private set; }

        /// <inheritdoc/>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            Container = container;
            return new() { Factory = static data => new TextBlock { Text = $"selected {data}" } };
        }
    }

    /// <summary>Provides deterministic header dimensions.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
