// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical presenter realization at the public ApplyTemplate boundary.</summary>
[NotInParallel]
public sealed class ContentPresenterApplyTemplateTests
{
    /// <summary>The item represented by each applied data template.</summary>
    private const string Item = "item";

    /// <summary>Canonical content remains deferred until ApplyTemplate realizes and seals its definition.</summary>
    /// <param name="deferred">Whether to construct the definition from deferred XAML.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalDataTemplateRealizesAndSealsOnApply(bool deferred)
    {
        const string markup = "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
            "<AdornedElementPlaceholder /></DataTemplate>";
        var template = deferred
            ? (DataTemplate)XamlReader.Parse(markup)
            : new DataTemplate { VisualTree = new(typeof(AdornedElementPlaceholder)) };
        var presenter = new ContentPresenter { Content = Item, ContentTemplate = template };
        await Assert.That(template.IsSealed).IsFalse();
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(0);

        var applied = presenter.ApplyTemplate();
        var placeholder = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(presenter, 0);

        await Assert.That(applied).IsTrue();
        await Assert.That(template.IsSealed).IsTrue();
        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.DataContext).IsEqualTo(Item);
        await Assert.That(presenter.ApplyTemplate()).IsFalse();
    }

    /// <summary>Compiler-owned construction receives its owner before initialization during ApplyTemplate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompiledDataTemplateRealizesAndSealsOnApply()
    {
        var template = new DataTemplate();
        CompiledTemplate.SetFactory(template, static (_, initialize) =>
        {
            var placeholder = new AdornedElementPlaceholder();
            placeholder.BeginInit();
            initialize(placeholder);
            placeholder.EndInit();
            return placeholder;
        });
        var presenter = new ContentPresenter { Content = Item, ContentTemplate = template };
        await Assert.That(template.IsSealed).IsFalse();

        await Assert.That(presenter.ApplyTemplate()).IsTrue();
        var placeholder = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(presenter, 0);
        await Assert.That(template.IsSealed).IsTrue();
        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.IsInitialized).IsTrue();
    }

    /// <summary>Handwritten portable factories retain their measurement-based realization policy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandwrittenFactoryKeepsPortableApplyBehavior()
    {
        var calls = 0;
        var template = new DataTemplate
        {
            Factory = _ =>
            {
                calls++;
                return new Border();
            },
        };
        var presenter = new ContentPresenter { Content = Item, ContentTemplate = template };

        await Assert.That(presenter.ApplyTemplate()).IsFalse();
        await Assert.That(template.IsSealed).IsFalse();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(0);
    }

    /// <summary>An explicit control template retains precedence over the content template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitControlTemplateRetainsPrecedence()
    {
        var dataTemplate = new DataTemplate { VisualTree = new(typeof(AdornedElementPlaceholder)) };
        var presenter = new ContentPresenter
        {
            Content = Item,
            ContentTemplate = dataTemplate,
            Template = new(typeof(ContentPresenter)) { VisualTree = new(typeof(Border)) },
        };

        await Assert.That(presenter.ApplyTemplate()).IsTrue();
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsTypeOf<Border>();
        await Assert.That(dataTemplate.IsSealed).IsFalse();
    }

    /// <summary>Initialization replacement cannot report an abandoned data tree as applied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantReplacementDefersToTheCurrentTemplate()
    {
        var presenter = new ContentPresenter { Content = Item };
        var replacement = new DataTemplate { VisualTree = new(typeof(Border)) };
        ControlTemplateInitializationTests.InitializationElement? abandoned = null;
        var factory = new FrameworkElementFactory(typeof(ControlTemplateInitializationTests.InitializationElement));
        factory.SetValue(
            ControlTemplateInitializationTests.InitializationElement.CallbackProperty,
            (Action<ControlTemplateInitializationTests.InitializationElement>)(element =>
            {
                abandoned = element;
                presenter.ContentTemplate = replacement;
            }));
        presenter.ContentTemplate = new() { VisualTree = factory };

        await Assert.That(presenter.ApplyTemplate()).IsFalse();
        await Assert.That(abandoned).IsNotNull();
        await Assert.That(abandoned!.TemplatedParent).IsNull();
        await Assert.That(presenter.ApplyTemplate()).IsTrue();
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsTypeOf<Border>();
        await Assert.That(replacement.IsSealed).IsTrue();
    }
}
