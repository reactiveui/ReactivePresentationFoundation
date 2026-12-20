// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies portable content and item visual generation.</summary>
[NotInParallel]
public sealed class ContentAndItemsTests
{
    /// <summary>The available layout extent.</summary>
    private const double AvailableExtent = 100;

    /// <summary>The arranged checkbox height.</summary>
    private const double BoxHeight = 30;

    /// <summary>The item and drawing pair count.</summary>
    private const int PairCount = 2;

    /// <summary>The observed checked-state count.</summary>
    private const int StateCount = 4;

    /// <summary>The replacement content text.</summary>
    private const string SecondText = "second";

    /// <summary>The local item text.</summary>
    private const string LocalText = "local";

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers a deterministic text measurement service for layout tests.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies that content templates get isolated data trees and replace old visuals.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ContentTemplateCreatesAndReplacesVisuals()
    {
        var control = new ContentControl
        {
            Content = "first",
            ContentTemplate = new DataTemplate { Factory = static item => new TextBlock { Text = item?.ToString() ?? string.Empty } }
        };
        control.Measure(new(AvailableExtent, AvailableExtent));

        // As in WPF, the content presenter of the theme template generates the content.
        var first = ThemeTemplateTree.FindDescendant<TextBlock>(control)!;
        control.Content = SecondText;
        control.Measure(new(AvailableExtent, AvailableExtent));
        var second = ThemeTemplateTree.FindDescendant<TextBlock>(control)!;
        control.Arrange(new(0, 0, AvailableExtent, BoxHeight));
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(second.Text).IsEqualTo(SecondText);
        await Assert.That(second.DataContext).IsEqualTo(SecondText);
        await Assert.That(VisualTreeHelper.GetChildrenCount(control)).IsEqualTo(1);
    }

    /// <summary>Verifies observable source updates and source replacement.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ItemsSourceRefreshesAndReleasesPreviousVisuals()
    {
        var source = new ObservableCollection<string> { "first" };
        var items = new ItemsControl { ItemsSource = source };
        items.Measure(new(AvailableExtent, AvailableExtent));
        items.Arrange(new(0, 0, AvailableExtent, AvailableExtent));
        var host = (StackPanel)VisualTreeHelper.GetChild(items, 0);
        var previous = host.Children[0];
        source.Add(SecondText);
        items.Measure(new(AvailableExtent, AvailableExtent));
        await Assert.That(previous.VisualParent).IsSameReferenceAs(host);
        await Assert.That(host.Children[0]).IsSameReferenceAs(previous);
        await Assert.That(host.Children.Count).IsEqualTo(PairCount);
        items.ItemsSource = null;
        await Assert.That(previous.VisualParent).IsNull();
        _ = items.Items.Add(LocalText);
        items.Measure(new(AvailableExtent, AvailableExtent));
        await Assert.That(host.Children.Count).IsEqualTo(1);
        await Assert.That(((ContentPresenter)host.Children[0]).Content).IsEqualTo(LocalText);
    }

    /// <summary>Verifies three-state activation and observable checked transitions.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CheckBoxCyclesStatesAndDrawsIndicator()
    {
        var box = new CheckBox { IsThreeState = true, Content = "Choice" };
        var values = new List<object?>();
        using var subscription = box.ObserveValue(ToggleButton.IsCheckedProperty).Subscribe(new Observer<object?>(values.Add));
        box.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(box.IsChecked).IsTrue();
        box.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(box.IsChecked).IsNull();
        box.Measure(new(AvailableExtent, AvailableExtent));
        box.Arrange(new(0, 0, AvailableExtent, BoxHeight));
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);

        // As in WPF the check box draws nothing itself: its theme template shows the indeterminate mark.
        await Assert.That(drawing.Commands.Count).IsEqualTo(0);
        await Assert.That(((FrameworkElement)box.Template!.FindName("indeterminateMark", box)).Opacity).IsEqualTo(1.0);
        box.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(box.IsChecked).IsFalse();
        await Assert.That(values.Count).IsEqualTo(StateCount);
    }

    /// <summary>Verifies owner content changes reach an applied control template.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ControlTemplatePresenterTracksContentChanges()
    {
        var button = new Button
        {
            Content = "initial",
            Template = new ControlTemplate { Factory = static _ => new ContentPresenter() }
        };
        button.Measure(new(AvailableExtent, AvailableExtent));
        button.Arrange(new(0, 0, AvailableExtent, BoxHeight));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(button, 0);
        button.Content = SecondText;
        button.Measure(new(AvailableExtent, AvailableExtent));
        await Assert.That(presenter.Content).IsEqualTo(SecondText);
        await Assert.That(((TextBlock)VisualTreeHelper.GetChild(presenter, 0)).Text).IsEqualTo(SecondText);
        button.Template = null;
        button.Measure(new(AvailableExtent, AvailableExtent));
        await Assert.That(presenter.VisualParent).IsNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(button)).IsEqualTo(1);
    }

    /// <summary>Verifies generated string content inherits the template owner's foreground.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ControlTemplateStringContentInheritsOwnerForeground()
    {
        var foreground = Brushes.White;
        var button = new Button
        {
            Content = "label",
            Foreground = foreground,
            Template = new ControlTemplate { Factory = static _ => new ContentPresenter() }
        };
        button.Measure(new(AvailableExtent, AvailableExtent));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(button, 0);
        var content = (TextBlock)VisualTreeHelper.GetChild(presenter, 0);
        await Assert.That(presenter.GetValue(Control.ForegroundProperty)).IsSameReferenceAs(foreground);
        await Assert.That(content.Foreground).IsSameReferenceAs(foreground);
    }

    /// <summary>Preserves explicit template attributes when owner content changes.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PresenterRetainsTemplateAttributes()
    {
        const double TemplateFontSize = 18;
        const double OwnerFontSize = 36;
        var presenter = new ContentPresenter();
        presenter.SetTemplateValue(ContentControl.ContentProperty, LocalText);
        presenter.SetTemplateValue(Control.FontSizeProperty, TemplateFontSize);
        var foreground = Brushes.Red;
        presenter.SetTemplateValue(Control.ForegroundProperty, foreground);
        var owner = new Button { Content = "owner", Template = new ControlTemplate { Factory = _ => presenter } };
        _ = owner.ApplyTemplate();
        owner.Content = SecondText;
        owner.FontSize = OwnerFontSize;
        owner.Foreground = Brushes.Black;
        await Assert.That(presenter.Content).IsEqualTo(LocalText);
        await Assert.That(presenter.GetValue(Control.FontSizeProperty)).IsEqualTo(TemplateFontSize);
        await Assert.That(presenter.GetValue(Control.ForegroundProperty)).IsSameReferenceAs(foreground);
    }

    /// <summary>Verifies implicit templates create independent presenter trees, including repeated data items.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ImplicitDataTemplateCreatesDistinctItemTrees()
    {
        const int ItemCount = 3;
        const string FirstItem = "alpha";
        const string SecondItem = "beta";
        var template = new DataTemplate(typeof(string)) { Factory = static item => new TextBlock { Text = item?.ToString() ?? string.Empty } };
        var items = new ItemsControl();
        items.Resources.Add(typeof(string), template);
        items.ItemTemplate = template;
        items.ItemTemplate = null;
        _ = items.Items.Add(FirstItem);
        _ = items.Items.Add(SecondItem);
        _ = items.Items.Add(FirstItem);
        items.Measure(new(AvailableExtent, AvailableExtent));
        items.Arrange(new(0, 0, AvailableExtent, AvailableExtent));
        var host = (StackPanel)VisualTreeHelper.GetChild(items, 0);
        var first = (ContentPresenter)host.Children[0];
        var second = (ContentPresenter)host.Children[1];
        var third = (ContentPresenter)host.Children[ItemCount - 1];
        var firstVisual = (TextBlock)VisualTreeHelper.GetChild(first, 0);
        var secondVisual = (TextBlock)VisualTreeHelper.GetChild(second, 0);
        var thirdVisual = (TextBlock)VisualTreeHelper.GetChild(third, 0);
        await Assert.That(host.Children.Count).IsEqualTo(ItemCount);
        await Assert.That(firstVisual.DataContext).IsEqualTo(FirstItem);
        await Assert.That(secondVisual.DataContext).IsEqualTo(SecondItem);
        await Assert.That(thirdVisual.DataContext).IsEqualTo(FirstItem);
        await Assert.That(firstVisual.Text).IsEqualTo(FirstItem);
        await Assert.That(secondVisual.Text).IsEqualTo(SecondItem);
        await Assert.That(thirdVisual.Text).IsEqualTo(FirstItem);
        await Assert.That(firstVisual).IsNotSameReferenceAs(secondVisual);
        await Assert.That(firstVisual).IsNotSameReferenceAs(thirdVisual);
        await Assert.That(secondVisual).IsNotSameReferenceAs(thirdVisual);
        await Assert.That(firstVisual.VisualParent).IsSameReferenceAs(first);
        await Assert.That(secondVisual.VisualParent).IsSameReferenceAs(second);
        await Assert.That(thirdVisual.VisualParent).IsSameReferenceAs(third);
        await Assert.That(new DataTemplate().LoadContent()).IsNull();
    }

    /// <summary>Verifies direct view content attaches before measure for inherited resources.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DirectContentAttachesBeforeLayout()
    {
        var leaf = new Label { Content = "leaf", OverridesDefaultStyle = true };
        var view = new UserControl { Content = leaf, OverridesDefaultStyle = true };
        var window = new Window { Content = view };
        window.Resources.Add(SecondText, SecondText);
        await Assert.That(view.Parent).IsSameReferenceAs(window);
        await Assert.That(leaf.VisualParent).IsSameReferenceAs(view);
        await Assert.That(leaf.FindResource(SecondText)).IsEqualTo(SecondText);
        window.Content = null;
        await Assert.That(view.Parent).IsNull();
    }

    /// <summary>Verifies state-specific events and subscription removal.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ToggleEventsFollowStateAndDetach()
    {
        var box = new CheckBox();
        var received = new List<RoutedEvent?>();
        RoutedEventHandler handler = (_, args) => received.Add(args.RoutedEvent);
        box.Checked += handler;
        box.Unchecked += handler;
        box.Indeterminate += handler;
        box.RaiseEvent(new(ButtonBase.ClickEvent));
        box.RaiseEvent(new(ButtonBase.ClickEvent));
        box.IsChecked = null;
        box.Checked -= handler;
        box.Unchecked -= handler;
        box.Indeterminate -= handler;
        box.IsChecked = true;
        const int eventCount = 3;
        const int indeterminateIndex = 2;
        await Assert.That(received.Count).IsEqualTo(eventCount);
        await Assert.That(received[0]).IsSameReferenceAs(ToggleButton.CheckedEvent);
        await Assert.That(received[1]).IsSameReferenceAs(ToggleButton.UncheckedEvent);
        await Assert.That(received[indeterminateIndex]).IsSameReferenceAs(ToggleButton.IndeterminateEvent);
    }

    /// <summary>Verifies custom checkbox templates control their full layout and drawing.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CheckBoxTemplateReplacesDefaultIndicator()
    {
        var box = new CheckBox { Template = new ControlTemplate { Factory = static _ => new Border() } };
        box.Measure(new(AvailableExtent, AvailableExtent));
        box.Arrange(new(0, 0, AvailableExtent, BoxHeight));
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(0);
        box.Template = null;
        box.Measure(new(AvailableExtent, AvailableExtent));
        box.Arrange(new(0, 0, AvailableExtent, BoxHeight));
        box.IsChecked = true;
        using var checkedDrawing = new DrawingRecorder();
        box.RenderDrawing(checkedDrawing);

        // A null local template replaces the theme template too, and as in WPF a check box without a template draws nothing.
        await Assert.That(box.Template).IsNull();
        await Assert.That(checkedDrawing.Commands.Count).IsEqualTo(0);
    }

    /// <summary>Verifies source items are visible through Items and direct mutation is rejected.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ItemsCollectionTracksAssignedSourceAndRejectsDirectChanges()
    {
        var source = new ObservableCollection<string> { "red", "green" };
        var items = new ItemsControl { ItemsSource = source };
        await Assert.That(items.Items.Count).IsEqualTo(PairCount);
        await Assert.That(items.Items[0]).IsEqualTo("red");
        await Assert.That(((System.Collections.IList)items.Items).IsReadOnly).IsTrue();
        await Assert.That(() => items.Items.Add("blocked")).Throws<InvalidOperationException>();
        await Assert.That(() => items.Items.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => items.Items.RemoveAt(0)).Throws<InvalidOperationException>();
        await Assert.That(() => items.Items[0] = "blocked").Throws<InvalidOperationException>();
        source.Move(0, 1);
        await Assert.That(items.Items[0]).IsEqualTo("green");
        await Assert.That(items.Items[1]).IsEqualTo("red");
        source.Add("blue");
        const int updatedCount = 3;
        await Assert.That(items.Items.Count).IsEqualTo(updatedCount);
        items.ItemsSource = new[] { "replacement" };
        await Assert.That(items.Items.Count).IsEqualTo(1);
        await Assert.That(items.Items[0]).IsEqualTo("replacement");
        source.Add("detached");
        await Assert.That(items.Items.Count).IsEqualTo(1);
        items.ItemsSource = null;
        await Assert.That(((System.Collections.IList)items.Items).IsReadOnly).IsFalse();
        await Assert.That(items.Items.Count).IsEqualTo(0);
        _ = items.Items.Add(LocalText);
        items.Items[0] = "updated";
        _ = items.Items.Add("another");
        items.Items.RemoveAt(1);
        await Assert.That(items.Items[0]).IsEqualTo("updated");
        items.Items.Clear();
        await Assert.That(items.Items.Count).IsEqualTo(0);
    }

    /// <summary>Provides deterministic text dimensions for visual-tree tests.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
