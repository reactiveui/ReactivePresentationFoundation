// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible content and item template selection.</summary>
[NotInParallel]
public sealed class DataTemplateSelectorTests
{
    /// <summary>The available layout extent.</summary>
    private const double Extent = 200;

    /// <summary>The number of items used by the selector refresh scenario.</summary>
    private const int PairCount = 2;

    /// <summary>The text produced by the replacement selector.</summary>
    private const string ReplacementText = "replacement";

    /// <summary>The text produced by an explicit template.</summary>
    private const string ExplicitText = "explicit";

    /// <summary>The text produced by selectors used through composed controls.</summary>
    private const string SelectedText = "selected";

    /// <summary>Stores the text measurer replaced for deterministic layout.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement for generated TextBlocks.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the text measurement service after each test.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Explicit templates take precedence while a null selector result reaches implicit and built-in presentation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentControlSelectsInWpfPrecedenceOrder()
    {
        var selector = new RecordingSelector(static (_, _) => null);
        var explicitTemplate = TextTemplate(ExplicitText);
        var implicitTemplate = TextTemplate("implicit");
        var data = new QueueItem("compile", true);
        var control = new ContentControl
        {
            Content = data,
            ContentTemplate = explicitTemplate,
            ContentTemplateSelector = selector,
        };
        control.Resources.Add(typeof(QueueItem), implicitTemplate);

        Layout(control);
        var explicitText = ChildText(control);
        var callsWithExplicitTemplate = selector.Calls.Count;
        control.ContentTemplate = null;
        Layout(control);
        var implicitText = ChildText(control);

        var visual = new Border();
        control.Content = visual;
        Layout(control);

        await Assert.That(explicitText).IsEqualTo(ExplicitText);
        await Assert.That(callsWithExplicitTemplate).IsEqualTo(0);
        await Assert.That(implicitText).IsEqualTo("implicit");
        await Assert.That(selector.Calls.Count).IsEqualTo(PairCount);

        // As in WPF, the content presenter of the theme template selects the template and presents the content.
        await Assert.That(((FrameworkElement)selector.Calls[0].Container).TemplatedParent).IsSameReferenceAs(control);
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetParent(visual)!).TemplatedParent).IsSameReferenceAs(control);
    }

    /// <summary>Selector reentry retires the obsolete template before its factory can observe replacement content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorReentryDoesNotInvokeStaleTemplateFactory()
    {
        var staleFactoryCalls = 0;
        var selectorCalls = 0;
        var staleTemplate = new DataTemplate
        {
            Factory = _ =>
            {
                staleFactoryCalls++;
                return new TextBlock { Text = "stale" };
            },
        };
        var replacementTemplate = TextTemplate(ReplacementText);
        ContentControl? control = null;
        var selector = new RecordingSelector((_, _) =>
        {
            selectorCalls++;
            if (selectorCalls == 1)
            {
                control!.Content = "replacement-content";
                return staleTemplate;
            }

            return replacementTemplate;
        });
        control = new() { Content = "original-content", ContentTemplateSelector = selector };

        Layout(control);

        await Assert.That(staleFactoryCalls).IsEqualTo(0);
        await Assert.That(selectorCalls).IsEqualTo(PairCount);
        await Assert.That(ChildText(control)).IsEqualTo(ReplacementText);
    }

    /// <summary>Replacing an item selector reuses realized containers and rebuilds every selected item view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemsControlSelectorReplacementRefreshesRetainedContainers()
    {
        var critical = TextTemplate("critical");
        var routine = TextTemplate("routine");
        var replacement = TextTemplate(ReplacementText);
        var firstSelector = new RecordingSelector((item, _) => item is QueueItem { Critical: true } ? critical : routine);
        var secondSelector = new RecordingSelector((_, _) => replacement);
        var items = new ItemsControl { ItemTemplateSelector = firstSelector };
        _ = items.Items.Add(new QueueItem("restore", true));
        _ = items.Items.Add(new QueueItem("verify", false));

        Layout(items);
        var host = (StackPanel)VisualTreeHelper.GetChild(items, 0);
        var firstContainer = (ContentPresenter)host.Children[0];
        var secondContainer = (ContentPresenter)host.Children[1];
        var firstText = ChildText(firstContainer);
        var secondText = ChildText(secondContainer);

        items.ItemTemplateSelector = secondSelector;
        Layout(items);

        await Assert.That(firstText).IsEqualTo("critical");
        await Assert.That(secondText).IsEqualTo("routine");
        await Assert.That(host.Children[0]).IsSameReferenceAs(firstContainer);
        await Assert.That(host.Children[1]).IsSameReferenceAs(secondContainer);
        await Assert.That(ChildText(firstContainer)).IsEqualTo(ReplacementText);
        await Assert.That(ChildText(secondContainer)).IsEqualTo(ReplacementText);
        await Assert.That(firstSelector.Calls.Count).IsEqualTo(PairCount);
        await Assert.That(firstSelector.Calls.TrueForAll(static call => call.Container is ContentPresenter)).IsTrue();
        await Assert.That(secondSelector.Calls.Count).IsEqualTo(PairCount);
    }

    /// <summary>Explicit templates coexist with selectors while display-member projection remains exclusive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemsControlPresentationSourceRulesMatchWpf()
    {
        var template = TextTemplate("template");
        var selector = new RecordingSelector((_, _) => template);
        var templateFirst = new ItemsControl { ItemTemplate = template, ItemTemplateSelector = selector };
        _ = templateFirst.Items.Add(new QueueItem(ExplicitText, true));
        var pathFirst = new ItemsControl { DisplayMemberPath = nameof(QueueItem.Title) };

        Layout(templateFirst);
        var host = (StackPanel)ThemeTemplateTree.ItemsHost(templateFirst);
        var container = (ContentPresenter)host.Children[0];

        await Assert.That(ChildText(container)).IsEqualTo("template");
        await Assert.That(selector.Calls.Count).IsEqualTo(0);
        await Assert.That(() => pathFirst.ItemTemplateSelector = selector).Throws<InvalidOperationException>();
    }

    /// <summary>Template presenters, headered content, combo faces, and tab headers receive selector state through composed paths.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComposedControlsForwardTemplateSelectors()
    {
        var template = TextTemplate(SelectedText);
        var selector = new RecordingSelector((_, _) => template);
        var presenter = new ContentPresenter();
        var button = new Button
        {
            Content = new QueueItem("button", false),
            ContentTemplateSelector = selector,
            Template = new ControlTemplate { Factory = _ => presenter },
        };
        Layout(button);

        var headered = new HeaderedContentControl
        {
            Header = "header",
            Content = new QueueItem("headered", false),
            ContentTemplateSelector = selector,
        };
        Layout(headered);

        var combo = new ComboBox { ItemTemplateSelector = selector };
        _ = combo.Items.Add(new QueueItem("combo", false));
        combo.SelectedIndex = 0;
        Layout(combo);

        var tabs = new TabControl { ItemTemplateSelector = selector };
        _ = tabs.Items.Add(new QueueItem("tab", false));
        _ = new StackPanel().Children.Add(tabs);
        Layout(tabs);

        await Assert.That(presenter.ContentTemplateSelector).IsSameReferenceAs(selector);
        await Assert.That(ChildText(presenter)).IsEqualTo(SelectedText);
        await Assert.That(FindDescendantText(headered, SelectedText)).IsTrue();
        await Assert.That(FindDescendantText(combo, SelectedText)).IsTrue();
        await Assert.That(FindDescendantText(tabs, SelectedText)).IsTrue();
    }

    /// <summary>An open ComboBox dropdown rebuilds generated buttons when its selector changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task OpenComboBoxDropDownRefreshesAfterSelectorReplacement()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var firstSelector = new RecordingSelector(static (_, _) => TextTemplate("first"));
            var secondSelector = new RecordingSelector(static (_, _) => TextTemplate("second"));
            var combo = new ComboBox { ItemTemplateSelector = firstSelector };
            _ = combo.Items.Add(new QueueItem("combo", false));
            var owner = new Window { Content = combo };
            try
            {
                owner.Show();
                combo.IsDropDownOpen = true;
                var dropDownField = typeof(ComboBox).GetField("_dropDown", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var dropDown = dropDownField.GetValue(combo)!;
                var panelField = dropDown.GetType().GetField("_panel", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var panel = (StackPanel)panelField.GetValue(dropDown)!;

                combo.ItemTemplateSelector = secondSelector;

                return (panel.Children.Count, ((ComboBoxItem)panel.Children[0]).ContentTemplateSelector, secondSelector);
            }
            finally
            {
                combo.IsDropDownOpen = false;
                owner.Close();
            }
        });

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.ContentTemplateSelector).IsSameReferenceAs(result.secondSelector);
    }

    /// <summary>Creates a fixed text template.</summary>
    /// <param name="text">The generated text.</param>
    /// <returns>The data template.</returns>
    private static DataTemplate TextTemplate(string text) => new() { Factory = _ => new TextBlock { Text = text } };

    /// <summary>Measures and arranges a control so deferred item presentation is realized.</summary>
    /// <param name="element">The element to lay out.</param>
    private static void Layout(UIElement element)
    {
        element.Measure(new(Extent, Extent));
        element.Arrange(new(0, 0, Extent, Extent));
        element.UpdateLayout();
    }

    /// <summary>Reads the generated text of a content control or presenter, below the content presenter of its theme template.</summary>
    /// <param name="control">The content control or presenter.</param>
    /// <returns>The generated text.</returns>
    private static string ChildText(FrameworkElement control) => ThemeTemplateTree.FindDescendant<TextBlock>(control)!.Text;

    /// <summary>Searches a realized subtree for a text value.</summary>
    /// <param name="root">The subtree root.</param>
    /// <param name="text">The expected text.</param>
    /// <returns>Whether the text exists.</returns>
    private static bool FindDescendantText(DependencyObject root, string text)
    {
        if (root is TextBlock block && block.Text == text)
        {
            return true;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (FindDescendantText(VisualTreeHelper.GetChild(root, index), text))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Records selector calls while delegating the template decision.</summary>
    /// <param name="select">The template decision.</param>
    private sealed class RecordingSelector(Func<object?, DependencyObject, DataTemplate?> select) : DataTemplateSelector
    {
        /// <summary>Gets every selection input in invocation order.</summary>
        public List<(object? Item, DependencyObject Container)> Calls { get; } = [];

        /// <inheritdoc/>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            Calls.Add((item, container));
            return select(item, container);
        }
    }

    /// <summary>A small data item selected by the test templates.</summary>
    /// <param name="Title">The item title.</param>
    /// <param name="Critical">Whether the critical template applies.</param>
    public sealed record QueueItem(string Title, bool Critical);
}
