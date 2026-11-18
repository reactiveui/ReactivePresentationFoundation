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
}
