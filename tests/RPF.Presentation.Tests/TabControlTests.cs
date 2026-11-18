// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies tab containers, selected-content ownership, navigation, and layout.</summary>
[NotInParallel]
public sealed class TabControlTests
{
    /// <summary>Stores the first tab's display text.</summary>
    private const string FirstText = "first";

    /// <summary>Stores the second tab's display text.</summary>
    private const string SecondText = "second";

    /// <summary>Stores the shared header text.</summary>
    private const string HeaderText = "header";

    /// <summary>Stores the available layout extent.</summary>
    private const double Extent = 200;

    /// <summary>Stores a deterministic tab header width.</summary>
    private const double HeaderWidth = 40;

    /// <summary>Stores a deterministic tab header height.</summary>
    private const double HeaderHeight = 20;

    /// <summary>Stores the expected index after inserting before the selected item.</summary>
    private const int ShiftedIndex = 2;

    /// <summary>Stores the previous global text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Provides deterministic text measurement for tab layout.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Explicit tab content has one visual owner and inactive content is detached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTabsTransferSelectedVisualWithoutAttachingInactiveContent()
    {
        var firstContent = new Border { Width = HeaderWidth, Height = HeaderHeight };
        var secondContent = new Border { Width = Extent, Height = Extent };
        var first = new TabItem { Header = FirstText, Content = firstContent };
        var second = new TabItem { Header = SecondText, Content = secondContent };
        var tabs = new TabControl();
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(second);
        Layout(tabs);
        var firstOwner = firstContent.VisualParent;
        var inactiveOwner = secondContent.VisualParent;
        tabs.SelectedIndex = 1;
        var releasedOwner = firstContent.VisualParent;
        var secondOwner = secondContent.VisualParent;
        var selectedContent = tabs.SelectedContent;
        var firstSelected = first.IsSelected;
        var secondSelected = second.IsSelected;
        tabs.SelectedIndex = -1;
        await Assert.That(firstOwner).IsSameReferenceAs(ContentHost(tabs));
        await Assert.That(inactiveOwner).IsNull();
        await Assert.That(releasedOwner).IsNull();
        await Assert.That(secondOwner).IsSameReferenceAs(firstOwner);
        await Assert.That(selectedContent).IsSameReferenceAs(secondContent);
        await Assert.That(firstSelected).IsFalse();
        await Assert.That(secondSelected).IsTrue();
        await Assert.That(secondContent.VisualParent).IsNull();
        await Assert.That(tabs.SelectedContent).IsNull();
    }

    /// <summary>A preselected tab and later container selection update all dependent state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreselectedExplicitTabAndAttachedSelectionSynchronizeOwner()
    {
        var first = new TabItem { Header = FirstText, Content = "one" };
        var second = new TabItem { Header = SecondText, Content = "two", IsSelected = true };
        var tabs = new TabControl();
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(second);
        var initial = tabs.SelectedIndex;
        Selector.SetIsSelected(first, true);
        await Assert.That(initial).IsEqualTo(1);
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
        await Assert.That(tabs.SelectedContent).IsEqualTo("one");
        await Assert.That(first.IsSelected).IsTrue();
        await Assert.That(second.IsSelected).IsFalse();
        await Assert.That(TabItem.IsSelectedProperty).IsSameReferenceAs(Selector.IsSelectedProperty);
    }

    /// <summary>Generated containers preserve identity through insertion and release removed content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceInsertionPreservesSelectionAndGeneratedContainerIdentity()
    {
        var source = new ObservableCollection<object> { FirstText, SecondText };
        var tabs = new TabControl { ItemsSource = source, SelectedIndex = 1 };
        Layout(tabs);
        var host = Headers(tabs);
        var selected = (TabItem)host.VisualChildren[1];
        var events = 0;
        tabs.SelectionChanged += (_, _) => events++;
        source.Insert(0, "inserted");
        Layout(tabs);
        var movedContainer = host.VisualChildren[ShiftedIndex];
        var shiftedIndex = tabs.SelectedIndex;
        var shiftedContent = tabs.SelectedContent;
        var insertionEvents = events;
        source.RemoveAt(ShiftedIndex);
        Layout(tabs);
        await Assert.That(movedContainer).IsSameReferenceAs(selected);
        await Assert.That(shiftedIndex).IsEqualTo(ShiftedIndex);
        await Assert.That(shiftedContent).IsEqualTo(SecondText);
        await Assert.That(insertionEvents).IsEqualTo(0);
        await Assert.That(selected.VisualParent).IsNull();
        await Assert.That(selected.IsSelected).IsFalse();
        await Assert.That(tabs.SelectedContent).IsEqualTo(FirstText);
    }

    /// <summary>Changing selected content releases its previous direct visual immediately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedTabContentReplacementUpdatesVisualAndComputedContent()
    {
        var previous = new Border();
        var replacement = new Border();
        var tab = new TabItem { Header = HeaderText, Content = previous };
        var tabs = new TabControl();
        _ = tabs.Items.Add(tab);
        tab.Content = replacement;
        await Assert.That(previous.VisualParent).IsNull();
        await Assert.That(replacement.VisualParent).IsSameReferenceAs(ContentHost(tabs));
        await Assert.That(tabs.SelectedContent).IsSameReferenceAs(replacement);
    }

    /// <summary>Arrow navigation wraps and skips disabled and collapsed headers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderNavigationSkipsDisabledAndCollapsedTabs()
    {
        var tabs = new TabControl();
        var first = new TabItem { Header = FirstText, Content = "one" };
        var disabled = new TabItem { Header = "disabled", IsEnabled = false };
        var collapsed = new TabItem { Header = "collapsed", Visibility = Visibility.Collapsed };
        var last = new TabItem { Header = "last", Content = "last" };
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(disabled);
        _ = tabs.Items.Add(collapsed);
        _ = tabs.Items.Add(last);
        Layout(tabs);
        SendKey(tabs, System.Windows.Input.Key.Right);
        var afterRight = tabs.SelectedItem;
        SendKey(tabs, System.Windows.Input.Key.Right);
        var afterWrap = tabs.SelectedItem;
        SendKey(tabs, System.Windows.Input.Key.End);
        var afterEnd = tabs.SelectedItem;
        SendKey(tabs, System.Windows.Input.Key.Tab, System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift);
        var afterControlShiftTab = tabs.SelectedItem;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(afterRight).IsSameReferenceAs(last);
        await Assert.That(afterWrap).IsSameReferenceAs(first);
        await Assert.That(afterEnd).IsSameReferenceAs(last);
        await Assert.That(afterControlShiftTab).IsSameReferenceAs(first);
    }

    /// <summary>Pointer and keyboard changes preserve two-way selection bindings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UserSelectionPreservesOwnerAndContainerBindings()
    {
        var source = new ComboBox();
        _ = source.Items.Add(FirstText);
        _ = source.Items.Add(SecondText);
        source.SelectedIndex = 0;
        var selectedSource = new TabItem();
        var tabs = new TabControl();
        var first = new TabItem { Header = FirstText };
        var second = new TabItem { Header = SecondText };
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(second);
        using var ownerBinding = tabs.SetBinding(Selector.SelectedIndexProperty, new Binding(nameof(Selector.SelectedIndex)) { Source = source });
        using var containerBinding = second.SetBinding(TabItem.IsSelectedProperty, new Binding(nameof(TabItem.IsSelected)) { Source = selectedSource });
        Layout(tabs);
        second.DispatchPointerPressed(new(1, 1));
        var ownerAfterPointer = source.SelectedIndex;
        var containerAfterPointer = selectedSource.IsSelected;
        source.SelectedIndex = 0;
        var selectedAfterSource = tabs.SelectedIndex;
        var containerAfterSource = selectedSource.IsSelected;
        SendKey(tabs, System.Windows.Input.Key.End);
        var ownerAfterKeyboard = source.SelectedIndex;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(ownerAfterPointer).IsEqualTo(1);
        await Assert.That(containerAfterPointer).IsTrue();
        await Assert.That(selectedAfterSource).IsEqualTo(0);
        await Assert.That(containerAfterSource).IsFalse();
        await Assert.That(ownerAfterKeyboard).IsEqualTo(1);
    }

    /// <summary>Disabled owners reject pointer activation even if a child receives direct dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledOwnerDoesNotAcceptPointerOrKeyboardSelection()
    {
        var tabs = new TabControl { IsEnabled = false };
        var first = new TabItem { Header = FirstText };
        var second = new TabItem { Header = SecondText };
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(second);
        Layout(tabs);
        second.DispatchPointerPressed(new(1, 1));
        SendKey(tabs, System.Windows.Input.Key.End);
        await Assert.That(tabs.SelectedItem).IsSameReferenceAs(first);
        await Assert.That(second.IsSelected).IsFalse();
    }

    /// <summary>Tab templates override owner defaults and selectors receive the selected content presenter, as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedContentTemplatePrecedenceAndSelectorAreHonored()
    {
        var ownerTemplate = new DataTemplate { Factory = static value => new TextBlock { Text = $"owner:{value}" } };
        var tabTemplate = new DataTemplate { Factory = static value => new TextBlock { Text = $"tab:{value}" } };
        var selector = new RecordingSelector();
        var tabs = new TabControl { ContentTemplate = ownerTemplate };
        var tab = new TabItem { Header = HeaderText, Content = "body", ContentTemplate = tabTemplate };
        _ = tabs.Items.Add(tab);
        Layout(tabs);
        var explicitText = ((TextBlock)ContentHost(tabs).VisualChildren[0]).Text;
        var selectedTemplate = tabs.SelectedContentTemplate;
        tab.ContentTemplate = null;
        tab.ContentTemplateSelector = selector;
        Layout(tabs);
        var selectedText = ((TextBlock)ContentHost(tabs).VisualChildren[0]).Text;
        await Assert.That(explicitText).IsEqualTo("tab:body");
        await Assert.That(selectedTemplate).IsSameReferenceAs(tabTemplate);
        await Assert.That(selectedText).IsEqualTo("selected:body");
        await Assert.That(selector.Container).IsSameReferenceAs(ContentHost(tabs));
        await Assert.That(tabs.SelectedContentTemplateSelector).IsSameReferenceAs(selector);
    }

    /// <summary>String formats affect presentation while preserving the unformatted selected content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedContentFormatOverridesOwnerWithoutChangingRawContent()
    {
        var tabs = new TabControl { ContentStringFormat = "owner:{0}" };
        var tab = new TabItem { Header = HeaderText, Content = "body", ContentStringFormat = "tab:{0}" };
        _ = tabs.Items.Add(tab);
        Layout(tabs);
        var tabText = ((TextBlock)ContentHost(tabs).VisualChildren[0]).Text;
        tab.ContentStringFormat = null;
        Layout(tabs);
        var ownerText = ((TextBlock)ContentHost(tabs).VisualChildren[0]).Text;
        await Assert.That(tabText).IsEqualTo("tab:body");
        await Assert.That(ownerText).IsEqualTo("owner:body");
        await Assert.That(tabs.SelectedContent).IsEqualTo("body");
        await Assert.That(tabs.SelectedContentStringFormat).IsEqualTo("owner:{0}");
    }

    /// <summary>Each dock edge places headers and content on complementary sides.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DockPlacementPositionsHeadersAndUpdatesTabPlacement()
    {
        var tabs = new TabControl();
        var tab = new TabItem { Header = new Border { Width = HeaderWidth, Height = HeaderHeight }, Content = new Border() };
        _ = tabs.Items.Add(tab);
        Layout(tabs);
        var top = (Headers(tabs).Bounds, ContentArea(tabs).Bounds);
        tabs.TabStripPlacement = Dock.Bottom;
        Layout(tabs);
        var bottom = (Headers(tabs).Bounds, ContentArea(tabs).Bounds);
        tabs.TabStripPlacement = Dock.Left;
        Layout(tabs);
        var left = (Headers(tabs).Bounds, ContentArea(tabs).Bounds);
        tabs.TabStripPlacement = Dock.Right;
        Layout(tabs);
        var right = (Headers(tabs).Bounds, ContentArea(tabs).Bounds);
        await Assert.That(top.Item1.Bottom <= top.Item2.Top).IsTrue();
        await Assert.That(bottom.Item2.Bottom <= bottom.Item1.Top).IsTrue();
        await Assert.That(left.Item1.Right <= left.Item2.Left).IsTrue();
        await Assert.That(right.Item2.Right <= right.Item1.Left).IsTrue();
        await Assert.That(tab.TabStripPlacement).IsEqualTo(Dock.Right);
        await Assert.That(() => tabs.TabStripPlacement = (Dock)(-1)).Throws<ArgumentException>();
    }

    /// <summary>Selected-content and per-tab placement properties cannot be overwritten externally.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComputedPropertiesRemainReadOnly()
    {
        var tabs = new TabControl();
        var tab = new TabItem();
        await Assert.That(() => tabs.SetValue(TabControl.SelectedContentProperty, "invalid")).Throws<InvalidOperationException>();
        await Assert.That(() => tab.SetValue(TabItem.TabStripPlacementProperty, Dock.Left)).Throws<InvalidOperationException>();
    }

    /// <summary>An explicit template releases the default content and can restore it later.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitControlTemplateReplacesAndRestoresDefaultVisuals()
    {
        var content = new Border();
        var tabs = new TabControl();
        _ = tabs.Items.Add(new TabItem { Header = HeaderText, Content = content });
        Layout(tabs);
        tabs.Template = new ControlTemplate { Factory = static _ => new Border() };
        Layout(tabs);
        var templateCount = tabs.VisualChildren.Count;
        var templateRoot = tabs.VisualChildren[0];
        var templateContentParent = content.VisualParent;
        tabs.ClearValue(Control.TemplateProperty);
        Layout(tabs);
        await Assert.That(templateCount).IsEqualTo(1);
        await Assert.That(templateContentParent).IsNull();
        await Assert.That(tabs.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(tabs.VisualChildren[0]).IsNotSameReferenceAs(templateRoot);
        await Assert.That(content.VisualParent).IsSameReferenceAs(ContentHost(tabs));
    }

    /// <summary>Repeated data occurrences retain independently selectable generated containers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedDataOccurrencesSelectByContainerPosition()
    {
        var item = new object();
        var tabs = new TabControl();
        _ = tabs.Items.Add(item);
        _ = tabs.Items.Add(item);
        Layout(tabs);
        var first = (TabItem)Headers(tabs).VisualChildren[0];
        var second = (TabItem)Headers(tabs).VisualChildren[1];
        second.DispatchPointerPressed(new(1, 1));
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(tabs.SelectedIndex).IsEqualTo(1);
        await Assert.That(second.IsSelected).IsTrue();
        await Assert.That(first.IsSelected).IsFalse();
    }

    /// <summary>Nested routed selection handlers leave content and container flags consistent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantContainerSelectionReconcilesFinalState()
    {
        var tabs = new TabControl();
        var first = new TabItem { Header = FirstText, Content = "one" };
        var second = new TabItem { Header = SecondText, Content = "two" };
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(second);
        tabs.SelectedIndex = 1;
        first.AddHandler(Selector.SelectedEvent, (_, _) => tabs.SelectedIndex = 1);
        tabs.SelectedIndex = 0;
        await Assert.That(tabs.SelectedIndex).IsEqualTo(1);
        await Assert.That(tabs.SelectedContent).IsEqualTo("two");
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(second.IsSelected).IsTrue();
    }

    /// <summary>Failed realization of a foreign tab does not release the original owner's state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignContainerFailurePreservesOriginalOwner()
    {
        var content = new Border();
        var tab = new TabItem { Header = HeaderText, Content = content };
        var first = new TabControl();
        var second = new TabControl();
        _ = first.Items.Add(tab);
        await Assert.That(() => second.Items.Add(tab)).Throws<InvalidOperationException>();
        Layout(second);
        await Assert.That(second.Items.Count).IsEqualTo(0);
        await Assert.That(tab.Parent).IsSameReferenceAs(first);
        Layout(first);
        await Assert.That(first.SelectedContent).IsSameReferenceAs(content);
        await Assert.That(tab.IsSelected).IsTrue();
        await Assert.That(content.VisualParent).IsSameReferenceAs(ContentHost(first));
    }

    /// <summary>Selected direct content follows tab-local context and later inherited context changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedDirectContentUsesTabContextAndUpdatesInheritedContext()
    {
        var localContent = new TextBlock();
        var inheritedContent = new TextBlock();
        using var localBinding = localContent.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)));
        using var inheritedBinding = inheritedContent.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)));
        var tabs = new TabControl { DataContext = new TextBlock { Text = "owner" } };
        _ = tabs.Items.Add(new TabItem { Header = "local", Content = localContent, DataContext = new TextBlock { Text = "tab" } });
        _ = tabs.Items.Add(new TabItem { Header = "inherited", Content = inheritedContent });
        Layout(tabs);
        var localText = localContent.Text;
        tabs.SelectedIndex = 1;
        var inheritedText = inheritedContent.Text;
        tabs.DataContext = new TextBlock { Text = "updated" };
        await Assert.That(localText).IsEqualTo("tab");
        await Assert.That(inheritedText).IsEqualTo("owner");
        await Assert.That(inheritedContent.Text).IsEqualTo("updated");
    }

    /// <summary>The content text follows the foreground of the tab control without a new measure, while the header keeps the foreground of its tab, which the theme sets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForegroundChangesUpdateTheContentButNotTheThemedHeader()
    {
        var tabs = new TabControl();
        var tab = new TabItem { Header = HeaderText, Content = "body" };
        _ = tabs.Items.Add(tab);
        Layout(tabs);
        var header = (TextBlock)tab.VisualChildren[0].VisualChildren[1].VisualChildren[0];
        var content = (TextBlock)ContentHost(tabs).VisualChildren[0];
        var foreground = Brushes.Red;
        tabs.Foreground = foreground;
        await Assert.That(header.Foreground).IsSameReferenceAs(tab.Foreground);
        await Assert.That(content.Foreground).IsSameReferenceAs(foreground);
    }

    /// <summary>Collection deltas preserve the selected occurrence among repeated data references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateSelectionSurvivesInsertionAndOccurrenceRemoval()
    {
        var item = new object();
        var source = new ObservableCollection<object> { item, item };
        var tabs = new TabControl { ItemsSource = source, SelectedIndex = 1 };
        Layout(tabs);
        var selectedContainer = Headers(tabs).VisualChildren[1];
        source.Insert(0, "prefix");
        Layout(tabs);
        var shiftedIndex = tabs.SelectedIndex;
        var shiftedContainer = Headers(tabs).VisualChildren[ShiftedIndex];
        source.RemoveAt(1);
        Layout(tabs);
        await Assert.That(shiftedIndex).IsEqualTo(ShiftedIndex);
        await Assert.That(shiftedContainer).IsSameReferenceAs(selectedContainer);
        await Assert.That(tabs.SelectedIndex).IsEqualTo(1);
        await Assert.That(tabs.SelectedItem).IsSameReferenceAs(item);
    }

    /// <summary>Equal data items can supply different container content without stale selected projections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualItemsUpdateSelectedContainerContentWithoutSelectionChangedEvent()
    {
        object firstItem = 1;
        object secondItem = 1;
        var tabs = new TabControl();
        _ = tabs.Items.Add(firstItem);
        _ = tabs.Items.Add(secondItem);
        Layout(tabs);
        var first = (TabItem)Headers(tabs).VisualChildren[0];
        var second = (TabItem)Headers(tabs).VisualChildren[1];
        first.Content = "first content";
        second.Content = "second content";
        tabs.SelectedIndex = 1;
        await Assert.That(tabs.SelectedContent).IsEqualTo("second content");
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(second.IsSelected).IsTrue();
    }

    /// <summary>A foreign visual parent is rejected before the tab's content is stolen.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignVisualParentDoesNotTransferTabContent()
    {
        var content = new Border();
        var tab = new TabItem { Header = HeaderText, Content = content };
        var panel = new Grid();
        _ = panel.Children.Add(tab);
        var tabs = new TabControl();
        await Assert.That(() => tabs.Items.Add(tab)).Throws<InvalidOperationException>();
        await Assert.That(tab.VisualParent).IsSameReferenceAs(panel);
        await Assert.That(content.VisualParent).IsNull();
        await Assert.That(tabs.SelectedContent).IsNull();
    }

    /// <summary>A failed removed-tab notification still reconciles selection and permits future changes.</summary>
    /// <param name="realize">Whether the removed tab has been realized by layout.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingUnselectedHandlerPreservesErrorAndReconcilesRemainingSelection(bool realize)
    {
        var firstContent = new Border();
        var removedContent = new Border();
        var first = new TabItem { Header = FirstText, Content = firstContent };
        var removed = new TabItem { Header = SecondText, Content = removedContent };
        var tabs = new TabControl();
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(removed);
        tabs.SelectedIndex = 1;
        if (realize)
        {
            Layout(tabs);
        }

        var expected = new InvalidOperationException("Removed-tab callback failed.");
        removed.Unselected += (_, _) => throw expected;
        Exception? observed = null;
        try
        {
            tabs.Items.Remove(removed);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var selectedAfterFailure = tabs.SelectedItem;
        var contentAfterFailure = tabs.SelectedContent;
        _ = tabs.Items.Add(new TabItem { Header = "new" });
        Layout(tabs);
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(selectedAfterFailure).IsSameReferenceAs(first);
        await Assert.That(contentAfterFailure).IsSameReferenceAs(firstContent);
        await Assert.That(removedContent.VisualParent).IsNull();
        await Assert.That(removed.VisualParent).IsNull();
        await Assert.That(tabs.SelectedItem).IsSameReferenceAs(first);
    }

    /// <summary>Replacing an earlier duplicate preserves the later selected occurrence and its content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingEarlierDuplicatePreservesSelectedContainerAndContent()
    {
        var item = new object();
        var source = new ObservableCollection<object> { item, item };
        var tabs = new TabControl { ItemsSource = source, SelectedIndex = 1 };
        Layout(tabs);
        var selected = (TabItem)Headers(tabs).VisualChildren[1];
        var content = new Border();
        selected.Content = content;
        source[0] = new();
        var immediateContent = tabs.SelectedContent;
        var immediateIndex = tabs.SelectedIndex;
        var immediateSelection = selected.IsSelected;
        Layout(tabs);
        await Assert.That(immediateIndex).IsEqualTo(1);
        await Assert.That(immediateContent).IsSameReferenceAs(content);
        await Assert.That(immediateSelection).IsTrue();
        await Assert.That(Headers(tabs).VisualChildren[1]).IsSameReferenceAs(selected);
        await Assert.That(tabs.SelectedContent).IsSameReferenceAs(content);
    }

    /// <summary>Moving a repeated data occurrence preserves selected container content before the next layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateMoveUpdatesSelectedContentAndFlagsBeforeLayout()
    {
        const string SelectedBody = "moved selected body";
        var item = new object();
        var source = new ObservableCollection<object> { item, item };
        var tabs = new TabControl { ItemsSource = source };
        Layout(tabs);
        var first = (TabItem)Headers(tabs).VisualChildren[0];
        var second = (TabItem)Headers(tabs).VisualChildren[1];
        first.Content = SelectedBody;
        second.Content = "other body";
        source.Move(0, 1);
        var immediateIndex = tabs.SelectedIndex;
        var immediateContent = tabs.SelectedContent;
        var firstSelected = first.IsSelected;
        var secondSelected = second.IsSelected;
        Layout(tabs);
        await Assert.That(immediateIndex).IsEqualTo(1);
        await Assert.That(immediateContent).IsEqualTo(SelectedBody);
        await Assert.That(firstSelected).IsTrue();
        await Assert.That(secondSelected).IsFalse();
        await Assert.That(Headers(tabs).VisualChildren[1]).IsSameReferenceAs(first);
        await Assert.That(tabs.SelectedContent).IsEqualTo(SelectedBody);
    }

    /// <summary>An unrealized duplicate uses its raw data until its own container is generated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectingNewUnrealizedDuplicateDoesNotBorrowRetainedContainerContent()
    {
        var item = new object();
        var source = new ObservableCollection<object> { item, item };
        var tabs = new TabControl { ItemsSource = source };
        Layout(tabs);
        var first = (TabItem)Headers(tabs).VisualChildren[0];
        var second = (TabItem)Headers(tabs).VisualChildren[1];
        first.Content = "retained first body";
        second.Content = "retained second body";
        source.Insert(0, item);
        tabs.SelectedIndex = 0;
        var immediateContent = tabs.SelectedContent;
        var firstSelected = first.IsSelected;
        var secondSelected = second.IsSelected;
        Layout(tabs);
        var generated = (TabItem)Headers(tabs).VisualChildren[0];
        await Assert.That(immediateContent).IsSameReferenceAs(item);
        await Assert.That(firstSelected).IsFalse();
        await Assert.That(secondSelected).IsFalse();
        await Assert.That(tabs.SelectedContent).IsSameReferenceAs(item);
        await Assert.That(generated.IsSelected).IsTrue();
        await Assert.That(Headers(tabs).VisualChildren[1]).IsSameReferenceAs(first);
        await Assert.That(Headers(tabs).VisualChildren[ShiftedIndex]).IsSameReferenceAs(second);
    }

    /// <summary>Finds the panel of the template that holds the headers.</summary>
    /// <param name="tabs">The tab control.</param>
    /// <returns>The panel.</returns>
    private static Panel Headers(TabControl tabs) => (Panel)tabs.Template!.FindName("HeaderPanel", tabs);

    /// <summary>Finds the border of the template that surrounds the content.</summary>
    /// <param name="tabs">The tab control.</param>
    /// <returns>The border.</returns>
    private static Border ContentArea(TabControl tabs) => (Border)tabs.Template!.FindName("ContentPanel", tabs);

    /// <summary>Finds the presenter of the template that shows the content of the selected tab.</summary>
    /// <param name="tabs">The tab control.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter ContentHost(TabControl tabs) => (ContentPresenter)tabs.Template!.FindName("PART_SelectedContentHost", tabs);

    /// <summary>Measures and arranges a tab control in a deterministic rectangle.</summary>
    /// <param name="tabs">The control to lay out.</param>
    private static void Layout(TabControl tabs)
    {
        if (tabs.VisualParent is null)
        {
            _ = new StackPanel().Children.Add(tabs);
        }

        tabs.Measure(new(Extent, Extent));
        tabs.Arrange(new(0, 0, Extent, Extent));
        tabs.UpdateLayout();
    }

    /// <summary>Delivers a key through the public routed-input contract.</summary>
    /// <param name="tabs">The control receiving the key.</param>
    /// <param name="key">The key to deliver.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void SendKey(TabControl tabs, System.Windows.Input.Key key, System.Windows.Input.ModifierKeys modifiers = System.Windows.Input.ModifierKeys.None) =>
        tabs.RaiseEvent(new System.Windows.Input.KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Provides deterministic text dimensions independently of a native text backend.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Records the selected template's container.</summary>
    private sealed class RecordingSelector : DataTemplateSelector
    {
        /// <summary>Gets the last presentation container.</summary>
        internal DependencyObject? Container { get; private set; }

        /// <summary>Selects a deterministic content template.</summary>
        /// <param name="item">The selected data.</param>
        /// <param name="container">The selected tab.</param>
        /// <returns>The selected template.</returns>
        public override DataTemplate SelectTemplate(object? item, DependencyObject container)
        {
            Container = container;
            return new() { Factory = static value => new TextBlock { Text = $"selected:{value}" } };
        }
    }
}
