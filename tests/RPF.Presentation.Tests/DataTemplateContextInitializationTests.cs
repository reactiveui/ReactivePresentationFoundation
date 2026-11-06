// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks native data-template context precedence and initialization timing.</summary>
[NotInParallel]
public sealed class DataTemplateContextInitializationTests
{
    /// <summary>The explicit context retained in the template value layer.</summary>
    private const string ExplicitContext = "explicit-root";

    /// <summary>The context temporarily assigned through the ordinary local API.</summary>
    private const string RuntimeContext = "runtime-local";

    /// <summary>The diagnostic raised by the initialization failure scenario.</summary>
    private const string InitializationFailure = "context-initialization-failure";

    /// <summary>Both root and child see actual inheritance before their initialization completes.</summary>
    /// <param name="deferred">Whether the definition uses deferred XAML.</param>
    /// <param name="explicitContext">Whether the root defines a template-layer context.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RootAndChildObserveCanonicalContextDuringInitialization(bool deferred, bool explicitContext)
    {
        var item = new object();
        var template = CreateTemplate(deferred, explicitContext);
        var presenter = new ContentPresenter { Content = item, ContentTemplate = template, DataContext = "outer-context" };
        await Assert.That(presenter.ApplyTemplate()).IsTrue();
        var root = (DataTemplateContextProbe)VisualTreeHelper.GetChild(presenter, 0);
        var child = (DataTemplateContextProbe)root.Child;
        var expected = explicitContext ? ExplicitContext : item;

        await Assert.That(presenter.DataContext).IsSameReferenceAs(item);
        await Assert.That(root.ContextAtInitialization).IsEqualTo(expected);
        await Assert.That(child.ContextAtInitialization).IsEqualTo(expected);
        await Assert.That(root.ContextSourceAtInitialization).IsEqualTo(explicitContext ? BaseValueSource.ParentTemplate : BaseValueSource.Inherited);
        await Assert.That(child.ContextSourceAtInitialization).IsEqualTo(BaseValueSource.Inherited);
        await Assert.That(root.LocalContextAtInitialization).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(child.LocalContextAtInitialization).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(root.ParentAtInitialization).IsSameReferenceAs(presenter);
        await Assert.That(child.ParentAtInitialization).IsSameReferenceAs(root);

        root.DataContext = RuntimeContext;
        await Assert.That(child.DataContext).IsEqualTo((object)RuntimeContext);
        root.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(root.DataContext).IsEqualTo(expected);
        await Assert.That(child.DataContext).IsEqualTo(expected);
    }

    /// <summary>A context observer can replace content before the abandoned root starts construction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextChangeReentryRetiresTheOriginalRequest()
    {
        var item = new object();
        var replacementItem = new object();
        var presenter = new ContentPresenter { Content = item, ContentTemplate = CreateTemplate(false, false) };
        presenter.DataContextChanged += (_, args) =>
        {
            if (!ReferenceEquals(args.NewValue, item))
            {
                return;
            }

            presenter.Content = replacementItem;
        };

        await Assert.That(presenter.ApplyTemplate()).IsFalse();
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(0);
        await Assert.That(presenter.ApplyTemplate()).IsTrue();
        var root = (DataTemplateContextProbe)VisualTreeHelper.GetChild(presenter, 0);
        await Assert.That(root.ContextAtInitialization).IsSameReferenceAs(replacementItem);
        await Assert.That(presenter.DataContext).IsSameReferenceAs(replacementItem);
    }

    /// <summary>A throwing initialized handler cannot retain the provisionally attached root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedInitializationReleasesProvisionalRoot()
    {
        DataTemplateContextProbe? abandoned = null;
        var rootFactory = new FrameworkElementFactory(typeof(DataTemplateContextProbe));
        rootFactory.SetValue(
            DataTemplateContextProbe.CallbackProperty,
            (Action<DataTemplateContextProbe>)(element =>
            {
                abandoned = element;
                throw new InvalidOperationException(InitializationFailure);
            }));
        var presenter = new ContentPresenter { Content = new(), ContentTemplate = new() { VisualTree = rootFactory } };

        var failure = await Assert.That(() => presenter.ApplyTemplate()).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo(InitializationFailure);
        await Assert.That(abandoned).IsNotNull();
        await Assert.That(abandoned!.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(abandoned)).IsNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(0);
        presenter.ContentTemplate = new() { VisualTree = new(typeof(Border)) };
        await Assert.That(presenter.ApplyTemplate()).IsTrue();
    }

    /// <summary>Initialization-time replacement releases the old root and all of its template ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializedReentryRetiresProvisionalRoot()
    {
        DataTemplateContextProbe? abandoned = null;
        var replacement = new DataTemplate { VisualTree = new(typeof(Border)) };
        var presenter = new ContentPresenter { Content = new() };
        var rootFactory = new FrameworkElementFactory(typeof(DataTemplateContextProbe));
        rootFactory.SetValue(
            DataTemplateContextProbe.CallbackProperty,
            (Action<DataTemplateContextProbe>)(element =>
            {
                abandoned = element;
                presenter.ContentTemplate = replacement;
            }));
        presenter.ContentTemplate = new() { VisualTree = rootFactory };

        await Assert.That(presenter.ApplyTemplate()).IsFalse();
        await Assert.That(abandoned).IsNotNull();
        await Assert.That(abandoned!.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(abandoned)).IsNull();
        await Assert.That(presenter.ApplyTemplate()).IsTrue();
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsTypeOf<Border>();
    }

    /// <summary>Constructs equivalent framework-element factory and deferred context definitions.</summary>
    /// <param name="deferred">Whether to parse deferred XAML.</param>
    /// <param name="explicitContext">Whether to assign the root's template value.</param>
    /// <returns>The canonical data template.</returns>
    private static DataTemplate CreateTemplate(bool deferred, bool explicitContext)
    {
        if (deferred)
        {
            var context = explicitContext ? $" DataContext='{ExplicitContext}'" : string.Empty;
            return (DataTemplate)XamlReader.Parse(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests'>" +
                $"<local:DataTemplateContextProbe{context}><local:DataTemplateContextProbe /></local:DataTemplateContextProbe></DataTemplate>");
        }

        var factory = new FrameworkElementFactory(typeof(DataTemplateContextProbe));
        factory.AppendChild(new(typeof(DataTemplateContextProbe)));
        if (explicitContext)
        {
            factory.SetValue(FrameworkElement.DataContextProperty, ExplicitContext);
        }

        return new() { VisualTree = factory };
    }
}
