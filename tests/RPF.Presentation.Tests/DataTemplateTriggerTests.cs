// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the triggers of a data template apply to the tree the template created for a content presenter, as in WPF.</summary>
[NotInParallel]
public sealed class DataTemplateTriggerTests
{
    /// <summary>The name of the part the triggers set values on.</summary>
    private const string PartName = "Part";

    /// <summary>The width the template gives the part.</summary>
    private const double TemplateWidth = 20;

    /// <summary>The width a trigger gives the part.</summary>
    private const double ActiveWidth = 40;

    /// <summary>The height that activates a property condition of the part.</summary>
    private const double ActiveHeight = 7;

    /// <summary>The opacity the enter and exit storyboards animate to.</summary>
    private const double Faded = 0.25;

    /// <summary>The extent the presenters are measured in.</summary>
    private const double MeasureExtent = 100;

    /// <summary>The name of the storyboard an enter action begins.</summary>
    private const string Enter = "enter";

    /// <summary>The name of the storyboard an exit action begins.</summary>
    private const string Exit = "exit";

    /// <summary>Verifies a data trigger of a template made of a visual tree sets a named part while its binding matches the item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataTriggerSetsANamedPartOfTheVisualTree()
    {
        var template = CreateTreeTemplate();
        template.Triggers.Add(CreateFlagTrigger());
        var item = new Item();
        var presenter = new ContentPresenter { Content = item, ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        var part = (Border)template.FindName(PartName, presenter)!;
        var initial = part.Width;

        item.Flag = true;
        var active = part.Width;
        item.Flag = false;

        await Assert.That(double.IsNaN(initial)).IsTrue();
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(part.Width)).IsTrue();
    }

    /// <summary>Verifies a trigger that is active when the tree is created applies at once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActiveTriggerAppliesWhenTheTreeIsCreated()
    {
        var template = CreateTreeTemplate();
        template.Triggers.Add(CreateFlagTrigger());
        var presenter = new ContentPresenter { Content = new Item { Flag = true }, ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        var part = (Border)template.FindName(PartName, presenter)!;

        await Assert.That(part.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Verifies the same works for a template made by a factory, which registers its names in a name scope of its root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataTriggerSetsANamedPartOfAFactoryTree()
    {
        var template = CreateFactoryTemplate();
        template.Triggers.Add(CreateFlagTrigger());
        var item = new Item();
        var presenter = new ContentPresenter { Content = item, ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        presenter.Measure(new(MeasureExtent, MeasureExtent));
        var part = (Border)template.FindName(PartName, presenter)!;
        var initial = part.Width;

        item.Flag = true;
        var active = part.Width;
        item.Flag = false;

        await Assert.That(initial).IsEqualTo(TemplateWidth);
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(part.Width).IsEqualTo(TemplateWidth);
    }

    /// <summary>Verifies a property trigger without a source name reads the content presenter, the templated parent of the template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyTriggerWithoutSourceNameReadsTheContentPresenter()
    {
        var template = CreateTreeTemplate();
        var trigger = new Trigger { Property = FrameworkElement.TagProperty, Value = Enter };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth, PartName));
        template.Triggers.Add(trigger);
        var presenter = new ContentPresenter { Content = new Item(), ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        var part = (Border)template.FindName(PartName, presenter)!;
        part.Tag = Enter;
        var partOnly = part.Width;

        presenter.Tag = Enter;
        var active = part.Width;
        presenter.Tag = null;

        await Assert.That(double.IsNaN(partOnly)).IsTrue();
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(part.Width)).IsTrue();
    }

    /// <summary>Verifies a property trigger with a source name reads that part of the tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyTriggerWithASourceNameReadsThePart()
    {
        var template = CreateTreeTemplate();
        var trigger = new Trigger { SourceName = PartName, Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth, PartName));
        template.Triggers.Add(trigger);
        var presenter = new ContentPresenter { Content = new Item(), ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        var part = (Border)template.FindName(PartName, presenter)!;

        part.Height = ActiveHeight;
        var active = part.Width;
        part.Height = 0;

        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(part.Width)).IsTrue();
    }

    /// <summary>Verifies a template trigger value beats the value of the template and yields to a local value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriggerValueBeatsTheTemplateAndYieldsToALocalValue()
    {
        var template = CreateFactoryTemplate();
        template.Triggers.Add(CreateFlagTrigger());
        var item = new Item { Flag = true };
        var presenter = new ContentPresenter { Content = item, ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        presenter.Measure(new(MeasureExtent, MeasureExtent));
        var part = (Border)template.FindName(PartName, presenter)!;
        var triggered = part.Width;

        part.Width = ActiveWidth + 1;
        var local = part.Width;
        part.ClearValue(FrameworkElement.WidthProperty);

        await Assert.That(triggered).IsEqualTo(ActiveWidth);
        await Assert.That(local).IsEqualTo(ActiveWidth + 1);
        await Assert.That(part.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Verifies the enter and exit actions of a data template trigger run as its binding changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAndExitActionsRun()
    {
        var template = CreateTreeTemplate();
        var trigger = CreateFlagTrigger();
        trigger.EnterActions.Add(new BeginStoryboard { Name = Enter, Storyboard = CreateFade() });
        trigger.ExitActions.Add(new BeginStoryboard { Name = Exit, Storyboard = CreateFade() });
        template.Triggers.Add(trigger);
        var item = new Item();
        var presenter = new ContentPresenter { Content = item, ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        var part = (Border)template.FindName(PartName, presenter)!;
        var initial = (Began(presenter, Enter), Began(presenter, Exit));

        item.Flag = true;
        var entered = (Began(presenter, Enter), Began(presenter, Exit), part.HasAnimatedProperties);
        item.Flag = false;
        var exited = Began(presenter, Exit);

        await Assert.That(initial).IsEqualTo((false, false));
        await Assert.That(entered).IsEqualTo((true, false, true));
        await Assert.That(exited).IsTrue();
    }

    /// <summary>Verifies replacing the content retains the template tree and moves its trigger to the new source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewContentRetainsTheTreeAndChangesItsTriggerSource()
    {
        var template = CreateTreeTemplate();
        template.Triggers.Add(CreateFlagTrigger());
        var first = new Item();
        var second = new Item();
        var presenter = new ContentPresenter { Content = first, ContentTemplate = template };
        _ = presenter.ApplyTemplate();
        var oldPart = (Border)template.FindName(PartName, presenter)!;

        presenter.Content = second;
        _ = presenter.ApplyTemplate();
        var newPart = (Border)template.FindName(PartName, presenter)!;
        first.Flag = true;
        var oldIgnored = newPart.Width;
        second.Flag = true;

        await Assert.That(newPart).IsSameReferenceAs(oldPart);
        await Assert.That(double.IsNaN(oldIgnored)).IsTrue();
        await Assert.That(newPart.Width).IsEqualTo(ActiveWidth);
        await Assert.That(oldPart.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Verifies the trigger of a data template applies to the content of a content control that composes its own presenter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentControlWithoutATemplateAppliesTheTriggers()
    {
        var template = CreateFactoryTemplate();
        template.Triggers.Add(CreateFlagTrigger());
        var item = new Item();
        var control = new ContentControl { OverridesDefaultStyle = true, Content = item, ContentTemplate = template };
        control.Measure(new(MeasureExtent, MeasureExtent));
        var part = (Border)((Border)VisualTreeHelper.GetChild(control, 0)).Child!;

        item.Flag = true;

        await Assert.That(part.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Creates a data template made of a visual tree with a named part that has no width.</summary>
    /// <returns>The template.</returns>
    private static DataTemplate CreateTreeTemplate()
    {
        var part = new FrameworkElementFactory(typeof(Border), PartName);
        var root = new FrameworkElementFactory(typeof(Border));
        root.AppendChild(part);
        return new() { VisualTree = root };
    }

    /// <summary>Creates a data template made by a factory whose root has a name scope with the named part.</summary>
    /// <returns>The template.</returns>
    private static DataTemplate CreateFactoryTemplate() => new()
    {
        Factory = static _ =>
        {
            var part = new Border { Name = PartName };
            part.SetTemplateValue(FrameworkElement.WidthProperty, TemplateWidth);
            var root = new Border { Child = part };
            var names = new NameScope();
            NameScope.SetNameScope(root, names);
            names.RegisterName(PartName, part);
            return root;
        },
    };

    /// <summary>Creates a data trigger that sets the width of the part while the flag of the item is set.</summary>
    /// <returns>The trigger.</returns>
    private static DataTrigger CreateFlagTrigger()
    {
        var trigger = new DataTrigger { Binding = new Binding(nameof(Item.Flag)), Value = true };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth, PartName));
        return trigger;
    }

    /// <summary>Creates a storyboard that fades the part.</summary>
    /// <returns>The storyboard.</returns>
    private static Storyboard CreateFade()
    {
        var animation = new DoubleAnimation { To = Faded, Duration = TimeSpan.FromSeconds(1) };
        Storyboard.SetTargetProperty(animation, new(UIElement.OpacityProperty));
        Storyboard.SetTargetName(animation, PartName);
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        return storyboard;
    }

    /// <summary>Tells whether a named begin action has begun its storyboard for an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The name of the begin action.</param>
    /// <returns>Whether the storyboard was begun.</returns>
    private static bool Began(FrameworkElement element, string name) =>
        typeof(BeginStoryboard).GetMethod("FindStoryboard", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, name]) is not null;

    /// <summary>The data item of the templates.</summary>
    private sealed class Item : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets whether the flag is set.</summary>
        public bool Flag
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Flag)));
            }
        }
    }
}
