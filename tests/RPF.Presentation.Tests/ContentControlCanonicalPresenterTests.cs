// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the implicit presenter used by canonical content templates.</summary>
[NotInParallel]
public sealed class ContentControlCanonicalPresenterTests
{
    /// <summary>The item represented by each template instance.</summary>
    private const string Item = "item";

    /// <summary>Canonical factory and deferred templates initialize through a real presenter.</summary>
    /// <param name="deferred">Whether to use deferred XAML instead of a framework-element factory.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalTemplateUsesImplicitPresenter(bool deferred)
    {
        const string markup = "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
            "<AdornedElementPlaceholder /></DataTemplate>";
        var template = deferred
            ? (DataTemplate)XamlReader.Parse(markup)
            : new DataTemplate { VisualTree = new(typeof(AdornedElementPlaceholder)) };
        var owner = new ContentControl { OverridesDefaultStyle = true, Content = Item, ContentTemplate = template };
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);
        var placeholder = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(presenter, 0);

        await Assert.That(presenter.TemplatedParent).IsSameReferenceAs(owner);
        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.AdornedElement).IsNull();
        await Assert.That(placeholder.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(placeholder.DataContext).IsEqualTo(Item);
    }

    /// <summary>Replacing content templates retains the presenter and retires its previous template tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementRetainsPresenterAndClearsOldOwnership()
    {
        var owner = new ContentControl
        {
            OverridesDefaultStyle = true,
            Content = Item,
            ContentTemplate = new() { VisualTree = new(typeof(AdornedElementPlaceholder)) },
        };
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);
        var previous = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(presenter, 0);
        owner.ContentTemplate = new() { VisualTree = new(typeof(Border)) };
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var replacement = (Border)VisualTreeHelper.GetChild(presenter, 0);

        await Assert.That(VisualTreeHelper.GetChild(owner, 0)).IsSameReferenceAs(presenter);
        await Assert.That(previous.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(previous)).IsNull();
        await Assert.That(replacement.TemplatedParent).IsSameReferenceAs(presenter);
    }

    /// <summary>An explicit control template releases the implicit presenter and its data tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitControlTemplateRetiresImplicitPresenter()
    {
        var owner = new ContentControl
        {
            OverridesDefaultStyle = true,
            Content = Item,
            ContentTemplate = new() { VisualTree = new(typeof(AdornedElementPlaceholder)) },
        };
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);
        var previous = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(presenter, 0);
        owner.Template = new(typeof(ContentControl)) { VisualTree = new(typeof(Border)) };
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        await Assert.That(presenter.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(presenter)).IsNull();
        await Assert.That(previous.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(previous)).IsNull();
    }

    /// <summary>Initialization callbacks cannot leave an abandoned implicit presenter as a template owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantTemplateReplacementClearsAbandonedOwnership()
    {
        var replacement = new DataTemplate { VisualTree = new(typeof(Border)) };
        var owner = new ContentControl { OverridesDefaultStyle = true, Content = Item };
        ControlTemplateInitializationTests.InitializationElement? abandoned = null;
        var factory = new FrameworkElementFactory(typeof(ControlTemplateInitializationTests.InitializationElement));
        factory.SetValue(
            ControlTemplateInitializationTests.InitializationElement.CallbackProperty,
            (Action<ControlTemplateInitializationTests.InitializationElement>)(element =>
            {
                abandoned = element;
                owner.ContentTemplate = replacement;
            }));
        owner.ContentTemplate = new() { VisualTree = factory };
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        owner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);

        await Assert.That(abandoned).IsNotNull();
        await Assert.That(abandoned!.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(abandoned)).IsNull();
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsTypeOf<Border>();
        await Assert.That(presenter.ContentTemplate).IsSameReferenceAs(replacement);
    }
}
