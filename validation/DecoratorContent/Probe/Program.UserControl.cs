// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using OperationsDashboard.App;
using OperationsDashboard.Controls;

namespace RPF.Validation.DecoratorContent;

/// <summary>Observes a derived view using its inherited content and binding contracts.</summary>
internal static partial class Program
{
    /// <summary>Records effective metadata and actual inherited coercion without retaining a model outside the view.</summary>
    /// <param name="catalog">The actual generated dashboard.</param>
    /// <param name="model">The actual nonnull notifying model.</param>
    /// <returns>The observed scalar metadata and callback state.</returns>
    private static object DescribeDashboardMetadata(ControlCatalog catalog, DashboardViewModel model)
    {
        var view = catalog.FindName("CatalogUserControl") as DashboardStatusView ?? throw new InvalidOperationException("Missing derived dashboard view.");
        var metadata = (FrameworkPropertyMetadata)FrameworkElement.DataContextProperty.GetMetadata(typeof(DashboardStatusView));
        return new
        {
            metadata.Inherits,
            callbackPresent = metadata.CoerceValueCallback is not null,
            view.ContextCoercions,
            observedModel = ReferenceEquals(view.LastCoercedContext, model),
        };
    }

    /// <summary>Requires committed logical ownership, resource lookup and binding before any requested measure.</summary>
    /// <param name="catalog">The actual generated dashboard.</param>
    /// <param name="model">The actual nonnull notifying model.</param>
    private static void VerifyDashboardBeforeMeasure(ControlCatalog catalog, DashboardViewModel model)
    {
        var text = catalog.FindName("CatalogUserControlContext") as TextBlock ?? throw new InvalidOperationException("Missing UserControl bound text.");
        Require(catalog.VerifyUserControlBeforeMeasure() && ReferenceEquals(text.DataContext, model), "UserControl logical content, inherited context or resource failed before measure.");
        Require(text.Text == model.OperatorSummary, "UserControl inherited binding did not initialize before measure.");
    }

    /// <summary>Verifies actual inherited context and captures the displayed bound descendant.</summary>
    /// <param name="catalog">The actual generated dashboard.</param>
    /// <param name="model">The nonnull notifying model.</param>
    /// <param name="directory">The fresh output directory.</param>
    /// <param name="phase">The capture phase.</param>
    /// <returns>The actual focused PNG path.</returns>
    private static string CaptureDashboardUserControl(ControlCatalog catalog, DashboardViewModel model, string directory, string phase)
    {
        var text = catalog.FindName("CatalogUserControlContext") as TextBlock ?? throw new InvalidOperationException("Missing UserControl bound text.");
        var frame = catalog.FindName("CatalogUserControlFrame") as Border ?? throw new InvalidOperationException("Missing UserControl frame.");
        Require(catalog.VerifyUserControlContent() && ReferenceEquals(text.DataContext, model), "UserControl visual content or actual inherited context failed.");
        Require(text.Text == model.OperatorSummary, "UserControl inherited binding text failed.");
        Require(Positive(text) && Positive(frame), "UserControl bound descendants have empty arranged bounds.");
        var path = Path.Combine(directory, $"dashboard-usercontrol-{phase}.png");
        _ = RasterCapture.Capture(frame, path);
        return path;
    }
}
