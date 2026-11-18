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

    /// <summary>Custom controls retain visual and text content through the inherited markup contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CatalogMarkupCreatesCustomUserControlContent()
    {
        var context = new object();
        var catalog = new ControlCatalog { DataContext = context };
        var implicitView = catalog.FindName("CatalogImplicitContent") as DashboardStatusView;
        var explicitView = catalog.FindName("CatalogExplicitContent") as DashboardStatusView;
        var textView = catalog.FindName("CatalogTextContent") as DashboardStatusView;
        var implicitFrame = catalog.FindName("CatalogImplicitContentFrame") as Border;
        var explicitFrame = catalog.FindName("CatalogExplicitContentFrame") as Border;
        var implicitPrepared = IsContentPrepared(implicitView, implicitFrame, context);
        var explicitPrepared = IsContentPrepared(explicitView, explicitFrame, context);
        var textPrepared = textView is { Content: string text, ContentChanges: > 0 } &&
            text.Trim() == "Ready for the next shift" && textView.HasOnlyLogicalContent() && ReferenceEquals(textView.DataContext, context);
        await Assert.That(implicitPrepared).IsTrue();
        await Assert.That(explicitPrepared).IsTrue();
        await Assert.That(textPrepared).IsTrue();
    }

    /// <summary>Checks inherited context, resource lookup and the logical content relationship.</summary>
    /// <param name="view">The custom user control.</param>
    /// <param name="frame">The expected visual content.</param>
    /// <param name="context">The inherited data context.</param>
    /// <returns>Whether the content has the expected state.</returns>
    private static bool IsContentPrepared(DashboardStatusView? view, Border? frame, object context) =>
        view is { ContentChanges: > 0 } && frame is not null && ReferenceEquals(view.Content, frame) &&
        ReferenceEquals(frame.Parent, view) && view.HasOnlyLogicalContent() && ReferenceEquals(frame.DataContext, context) &&
        ReferenceEquals(frame.TryFindResource(DashboardStatusView.AccentResourceKey), view.Resources[DashboardStatusView.AccentResourceKey]);

    /// <summary>Checks both parent relationships and the inherited child property.</summary>
    /// <param name="card">The custom decorator.</param>
    /// <param name="frame">The expected child.</param>
    /// <returns>Whether the expected child is attached to the decorator.</returns>
    private static bool IsAttached(CatalogCard? card, Border? frame) =>
        card is not null && frame is not null && ReferenceEquals(card.Child, frame) &&
        ReferenceEquals(frame.Parent, card) && ReferenceEquals(System.Windows.Media.VisualTreeHelper.GetParent(frame), card);
}
