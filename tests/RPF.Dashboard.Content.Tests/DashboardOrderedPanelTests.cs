// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using OperationsDashboard.Controls;

namespace RPF.Dashboard.Content.Tests;

/// <summary>Checks the dashboard's mixed markup content policy.</summary>
public sealed class DashboardOrderedPanelTests
{
    /// <summary>Both markup append routes preserve text and visual ordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedContentPreservesOrder()
    {
        var panel = new OrderedPanel();
        var markup = (IAddChild)panel;
        markup.AddText(" Start ");
        markup.AddChild(new TextBlock { Text = "Center" });
        panel.Content.Add(" End ");
        var orderPreserved = panel.VerifyOrder();
        await Assert.That(orderPreserved).IsTrue();
    }

    /// <summary>The compiled dashboard markup constructs the same ordered content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CatalogMarkupCreatesMixedContent()
    {
        var catalog = new ControlCatalog();
        var panel = catalog.FindName("CatalogOrderedPanel") as OrderedPanel;
        var orderPreserved = panel?.VerifyOrder() == true;
        await Assert.That(orderPreserved).IsTrue();
    }

    /// <summary>Implicit and explicit markup attach both logical and visual decorator children.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CatalogMarkupCreatesCustomDecoratorChildren()
    {
        var catalog = new ControlCatalog();
        var implicitCard = catalog.FindName("CatalogImplicitCard") as CatalogCard;
        var explicitCard = catalog.FindName("CatalogExplicitCard") as CatalogCard;
        var implicitFrame = catalog.FindName("CatalogImplicitCardFrame") as Border;
        var explicitFrame = catalog.FindName("CatalogExplicitCardFrame") as Border;
        var implicitAttached = IsAttached(implicitCard, implicitFrame);
        var explicitAttached = IsAttached(explicitCard, explicitFrame);
        await Assert.That(implicitAttached).IsTrue();
        await Assert.That(explicitAttached).IsTrue();
    }

    /// <summary>Checks both parent relationships and the inherited child property.</summary>
    /// <param name="card">The custom decorator.</param>
    /// <param name="frame">The expected child.</param>
    /// <returns>Whether the expected child is attached to the decorator.</returns>
    private static bool IsAttached(CatalogCard? card, Border? frame) =>
        card is not null && frame is not null && ReferenceEquals(card.Child, frame) &&
        ReferenceEquals(frame.Parent, card) && ReferenceEquals(System.Windows.Media.VisualTreeHelper.GetParent(frame), card);
}
