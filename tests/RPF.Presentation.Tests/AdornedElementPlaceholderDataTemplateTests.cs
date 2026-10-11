// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks placeholder ownership across data template construction and retirement.</summary>
[NotInParallel]
public sealed class AdornedElementPlaceholderDataTemplateTests
{
    /// <summary>Stores the text measurement service restored after each isolated scenario.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text layout for the presenter's default replacement content.</summary>
    [Before(Test)]
    public void InstallTextMeasurer()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the text measurement service after queued presenter layout finishes.</summary>
    [After(Test)]
    public void RestoreTextMeasurer() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Canonical data trees assign their presenter before the placeholder initializes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryDataTemplateAssignsPresenterBeforeInitialization()
    {
        var placeholderFactory = new FrameworkElementFactory(typeof(AdornedElementPlaceholder));
        placeholderFactory.AppendChild(new(typeof(Border)));
        var rootFactory = new FrameworkElementFactory(typeof(Border));
        rootFactory.AppendChild(placeholderFactory);
        var template = new DataTemplate { VisualTree = rootFactory };
        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var root = (Border)VisualTreeHelper.GetChild(presenter, 0);
        var placeholder = (AdornedElementPlaceholder)root.Child;
        var child = (Border)placeholder.Child;

        await Assert.That(root.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(child.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.AdornedElement).IsNull();
        await Assert.That(placeholder.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(root.DataContext).IsEqualTo("item");

        presenter.ContentTemplate = null;
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(root.TemplatedParent).IsNull();
        await Assert.That(placeholder.TemplatedParent).IsNull();
        await Assert.That(child.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(root)).IsNull();
        await Assert.That(placeholder.Parent).IsSameReferenceAs(root);
        await Assert.That(child.Parent).IsSameReferenceAs(placeholder);
        await Assert.That(VisualTreeHelper.GetParent(placeholder)).IsSameReferenceAs(root);
        await Assert.That(VisualTreeHelper.GetParent(child)).IsSameReferenceAs(placeholder);
    }

    /// <summary>Deferred XAML applies the same owner scope without making standalone template loads valid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredDataTemplateAssignsPresenterOnlyWhenApplied()
    {
        const string markup = "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><AdornedElementPlaceholder /></DataTemplate>";
        var template = (DataTemplate)XamlReader.Parse(markup);
        await Assert.That(template.VisualTree).IsNull();
        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var placeholder = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(presenter, 0);

        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.AdornedElement).IsNull();
        await Assert.That(placeholder.DesiredSize).IsEqualTo(default(Size));
        var failure = await Assert.That(() => template.LoadContent()).Throws<XamlParseException>();
        await Assert.That(failure!.InnerException).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure.InnerException!.Message).IsEqualTo("Can only use AdornedElementPlaceholder as part of Template.");
    }

    /// <summary>Portable factory results receive ownership before actual attachment initializes them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PortableDataTemplateAssignsPresenterBeforeAttachment()
    {
        var placeholder = new AdornedElementPlaceholder();
        var template = new DataTemplate { Factory = _ => placeholder };
        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.DesiredSize).IsEqualTo(default(Size));
    }

    /// <summary>Callbacks that replace the presentation cannot leave ownership on an abandoned factory result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedDataTemplateReleasesProvisionalOwner()
    {
        var presenter = new ContentPresenter { Content = "item" };
        var abandoned = new Border();
        var replacement = new DataTemplate { VisualTree = new(typeof(Border)) };
        abandoned.DataContextChanged += (_, _) => presenter.ContentTemplate = replacement;
        presenter.ContentTemplate = new DataTemplate { Factory = _ => abandoned };
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        await Assert.That(presenter.ContentTemplate).IsSameReferenceAs(replacement);
        await Assert.That(abandoned.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(abandoned)).IsNull();
    }
}
