// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies retained tab identity, lifetime, and content input isolation.</summary>
[NotInParallel]
public sealed class BrowserTabRetentionTests
{
    /// <summary>The content border extent.</summary>
    private const int ContentExtent = 20;

    /// <summary>The arranged tab extent.</summary>
    private const int TabExtent = 200;

    /// <summary>The number of visited template occurrences.</summary>
    private const int VisitedOccurrenceCount = 2;

    /// <summary>The updated inactive binding value.</summary>
    private const string UpdatedText = "after";

    /// <summary>The text measurement service restored after each case.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic measurement before laying out tab headers.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores shared text measurement and keyboard focus after each test.</summary>
    [After(Test)]
    public void ClearFocus()
    {
        _ = System.Windows.Input.Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>Visited content keeps its visual owner without changing its public visibility.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedContentPreservesUserControlAndPublicVisibility()
    {
        var content = new UserControl { Content = new Border { Width = ContentExtent, Height = ContentExtent } };
        var inactive = new Border();
        var tabs = CreateTabs(content, inactive);
        Layout(tabs);
        var presenter = content.VisualParent;
        await Assert.That(inactive.VisualParent).IsNull();
        tabs.SelectedIndex = 1;
        await Assert.That(content.VisualParent).IsSameReferenceAs(presenter);
        await Assert.That(content.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(((UIElement)presenter!).Visibility).IsEqualTo(Visibility.Collapsed);
        tabs.SelectedIndex = 0;
        Layout(tabs);
        await Assert.That(content.VisualParent).IsSameReferenceAs(presenter);
        await Assert.That(((UIElement)presenter!).Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(tabs.SelectedContent).IsSameReferenceAs(content);
    }

    /// <summary>A selected data occurrence generates its template once across tab switches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedTemplateIsGeneratedOnceAndReplacedWhenPresentationChanges()
    {
        var creations = 0;
        var template = new DataTemplate
        {
            Factory = _ =>
            {
                creations++;
                return new Border();
            },
        };
        var tabs = CreateTabs(new(), new());
        tabs.ContentTemplate = template;
        Layout(tabs);
        var first = RetainedHost(tabs).VisualChildren[0].VisualChildren[0];
        tabs.SelectedIndex = 1;
        Layout(tabs);
        tabs.SelectedIndex = 0;
        Layout(tabs);
        await Assert.That(creations).IsEqualTo(VisitedOccurrenceCount);
        await Assert.That(RetainedHost(tabs).VisualChildren[0].VisualChildren[0]).IsSameReferenceAs(first);
        tabs.ContentTemplate = new() { Factory = static value => new Border() };
        Layout(tabs);
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(RetainedHost(tabs).VisualChildren.Count).IsEqualTo(1);
    }

    /// <summary>Retained bindings track tab context while the tab is inactive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InactiveContentKeepsBindingsAndTracksTabDataContext()
    {
        var text = new TextBlock();
        using var binding = text.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)));
        var tabs = CreateTabs(text, new Border());
        var first = (TabItem)tabs.Items[0]!;
        first.DataContext = new TextBlock { Text = "before" };
        Layout(tabs);
        var parent = text.VisualParent;
        tabs.SelectedIndex = 1;
        first.DataContext = new TextBlock { Text = UpdatedText };
        await Assert.That(text.Text).IsEqualTo(UpdatedText);
        tabs.SelectedIndex = 0;
        Layout(tabs);
        await Assert.That(text.VisualParent).IsSameReferenceAs(parent);
        await Assert.That(text.Text).IsEqualTo(UpdatedText);
    }

    /// <summary>Removing an occurrence and replacing inactive content release their presenters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovedOccurrencesAndChangedContentReleaseVisualOwnership()
    {
        var firstContent = new Border();
        var secondContent = new Border();
        var tabs = CreateTabs(firstContent, secondContent);
        Layout(tabs);
        tabs.SelectedIndex = 1;
        Layout(tabs);
        var oldPresenter = firstContent.VisualParent;
        ((TabItem)tabs.Items[0]!).Content = new Border();
        await Assert.That(firstContent.VisualParent).IsNull();
        await Assert.That(oldPresenter!.VisualParent).IsNull();
        tabs.Items.RemoveAt(1);
        await Assert.That(secondContent.VisualParent).IsNull();
    }

    /// <summary>Repeated data references retain distinct occurrence templates through reordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateOccurrencesKeepIndependentPresentationAcrossMove()
    {
        var item = new object();
        var source = new ObservableCollection<object> { item, item };
        var tabs = new TabControl { RetainsContent = true, ItemsSource = source, ContentTemplate = new() { Factory = static value => new Border() } };
        Layout(tabs);
        var firstPresenter = RetainedHost(tabs).VisualChildren[0];
        tabs.SelectedIndex = 1;
        Layout(tabs);
        var secondPresenter = RetainedHost(tabs).VisualChildren[1];
        source.Move(1, 0);
        Layout(tabs);
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
        await Assert.That(((UIElement)secondPresenter).Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(((UIElement)firstPresenter).Visibility).IsEqualTo(Visibility.Collapsed);
        source.RemoveAt(1);
        await Assert.That(firstPresenter.VisualParent).IsNull();
        await Assert.That(secondPresenter.VisualParent).IsSameReferenceAs(RetainedHost(tabs));
    }

    /// <summary>Hiding retained content clears its focus and continues navigation on the selected header.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenRetainedContentCannotReceiveFocus()
    {
        var editor = new TextBox();
        var tabs = CreateTabs(editor, new Border());
        Layout(tabs);
        _ = editor.Focus();
        tabs.SelectedIndex = 1;
        await Assert.That(System.Windows.Input.Keyboard.FocusedElement).IsSameReferenceAs(tabs.Items[1]);
        await Assert.That(editor.Focus()).IsFalse();
        await Assert.That(editor.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(((UIElement)editor.VisualParent!).Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Unhandled content arrows and endpoints remain available to child editors.</summary>
    /// <param name="key">The content key.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(System.Windows.Input.Key.Right)]
    [Arguments(System.Windows.Input.Key.Left)]
    [Arguments(System.Windows.Input.Key.Home)]
    [Arguments(System.Windows.Input.Key.End)]
    public async Task ContentKeysDoNotChangeSelectedTabs(System.Windows.Input.Key key)
    {
        var content = new Border { Focusable = true };
        var tabs = CreateTabs(content, new Border());
        Layout(tabs);
        _ = content.Focus();
        var input = new System.Windows.Input.KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent };
        content.RaiseEvent(input);
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
        await Assert.That(input.Handled).IsFalse();
    }

    /// <summary>The default retains the upstream detached-content behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetentionDefaultsOffAndCanBeDisabledAfterUse()
    {
        await Assert.That(new TabControl().RetainsContent).IsFalse();
        var content = new Border();
        var tabs = CreateTabs(content, new Border());
        Layout(tabs);
        tabs.SelectedIndex = 1;
        tabs.RetainsContent = false;
        await Assert.That(content.VisualParent).IsNull();
        tabs.SelectedIndex = 0;
        await Assert.That(content.VisualParent).IsSameReferenceAs(ContentHost(tabs));
        tabs.SelectedIndex = 1;
        await Assert.That(content.VisualParent).IsNull();
    }

    /// <summary>Navigation explicitly delivered to a tab strip ignores focus owned by another view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitHeaderNavigationUsesItsEventSource()
    {
        var tabs = CreateTabs(new Border(), new Border());
        var other = CreateTabs(new Border(), new Border());
        Layout(tabs);
        Layout(other);
        var foreignHeader = (TabItem)other.Items[0]!;
        _ = foreignHeader.Focus();
        var input = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Right) { RoutedEvent = UIElement.KeyDownEvent };
        tabs.RaiseEvent(input);
        var selected = tabs.SelectedIndex;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(selected).IsEqualTo(1);
        await Assert.That(input.Handled).IsTrue();
    }

    /// <summary>A tab selector overrides the owner template and retains the resolved tree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TabSelectorOverridesOwnerTemplateWithoutReselectingRetainedContent()
    {
        var selector = new RetentionSelector();
        var tabs = CreateTabs(new(), new Border());
        tabs.ContentTemplate = new() { Factory = static value => new TextBlock { Text = "owner" } };
        ((TabItem)tabs.Items[0]!).ContentTemplateSelector = selector;
        Layout(tabs);
        var first = RetainedHost(tabs).VisualChildren[0].VisualChildren[0];
        var count = selector.Selections;
        tabs.SelectedIndex = 1;
        Layout(tabs);
        tabs.SelectedIndex = 0;
        Layout(tabs);
        await Assert.That(first).IsTypeOf<Border>();
        await Assert.That(tabs.SelectedContentTemplate).IsNull();
        await Assert.That(tabs.SelectedContentTemplateSelector).IsSameReferenceAs(selector);
        await Assert.That(selector.Selections).IsEqualTo(count);
        await Assert.That(RetainedHost(tabs).VisualChildren[0].VisualChildren[0]).IsSameReferenceAs(first);
    }

    /// <summary>An explicit control template releases default retained content ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitControlTemplateReleasesRetainedDefaultPresentations()
    {
        var content = new Border();
        var tabs = CreateTabs(content, new Border());
        Layout(tabs);
        var presenter = content.VisualParent;
        tabs.Template = new() { Factory = static owner => new Border() };
        Layout(tabs);
        await Assert.That(content.VisualParent).IsNull();
        await Assert.That(presenter!.VisualParent).IsNull();
        await Assert.That(tabs.SelectedContent).IsSameReferenceAs(content);
    }

    /// <summary>Creates two explicit tab occurrences with retention enabled.</summary>
    /// <param name="first">The first content.</param>
    /// <param name="second">The second content.</param>
    /// <returns>The tab control.</returns>
    private static TabControl CreateTabs(object first, object second)
    {
        var tabs = new TabControl { RetainsContent = true };
        _ = tabs.Items.Add(new TabItem { Header = "first", Content = first });
        _ = tabs.Items.Add(new TabItem { Header = "second", Content = second });
        return tabs;
    }

    /// <summary>Finds the grid that holds the retained presentations, which the selected content presenter of the template shows.</summary>
    /// <param name="tabs">The tab control.</param>
    /// <returns>The grid.</returns>
    private static Visual RetainedHost(TabControl tabs) => ContentHost(tabs).VisualChildren[0];

    /// <summary>Finds the presenter of the template that shows the content of the selected tab.</summary>
    /// <param name="tabs">The tab control.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter ContentHost(TabControl tabs) => (ContentPresenter)tabs.Template!.FindName("PART_SelectedContentHost", tabs);

    /// <summary>Measures and arranges the default tab layout.</summary>
    /// <param name="tabs">The tab control.</param>
    private static void Layout(TabControl tabs)
    {
        if (tabs.VisualParent is null)
        {
            _ = new StackPanel().Children.Add(tabs);
        }

        tabs.Measure(new(TabExtent, TabExtent));
        tabs.Arrange(new(0, 0, TabExtent, TabExtent));
        tabs.UpdateLayout();
    }

    /// <summary>Returns a fresh template on each selection to detect unnecessary resolution.</summary>
    private sealed class RetentionSelector : DataTemplateSelector
    {
        /// <summary>Gets the number of template resolutions.</summary>
        internal int Selections { get; private set; }

        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object? item, DependencyObject container)
        {
            Selections++;
            return new() { Factory = static value => new Border() };
        }
    }
}
