// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks genuine selector reentry into owner template replacement.</summary>
[NotInParallel]
public sealed class HeaderedItemsControlReentryTests
{
    /// <summary>The layout extent.</summary>
    private const double Extent = 100;

    /// <summary>A real selector may replace the owner's template before returning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorInstallingExplicitTemplateLeavesDefaultHeaderDetached()
    {
        var header = new Border();
        var templateRoot = new Border();
        var control = new HeaderedItemsControl { Header = header };
        var defaultPresenter = (ContentPresenter)control.VisualChildren[1];
        var replacement = new ControlTemplate { Factory = _ => templateRoot };
        control.HeaderTemplateSelector = new TemplateReplacingSelector(replacement);
        control.Measure(new(Extent, Extent));
        await Assert.That(control.Template).IsSameReferenceAs(replacement);
        await Assert.That(control.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(control.VisualChildren[0]).IsSameReferenceAs(templateRoot);
        await Assert.That(defaultPresenter.VisualParent).IsNull();
        await Assert.That(defaultPresenter.Content).IsNull();
        await Assert.That(header.VisualParent).IsNull();
    }

    /// <summary>Returns ordinary direct-header presentation after replacing the owner template.</summary>
    /// <param name="replacement">The actual replacement control template.</param>
    private sealed class TemplateReplacingSelector(ControlTemplate replacement) : DataTemplateSelector
    {
        /// <summary>Selects no data template and installs an actual control template.</summary>
        /// <param name="item">The actual header.</param>
        /// <param name="container">The actual header owner.</param>
        /// <returns>No data template.</returns>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            ((HeaderedItemsControl)container).Template = replacement;
            return null;
        }
    }
}
