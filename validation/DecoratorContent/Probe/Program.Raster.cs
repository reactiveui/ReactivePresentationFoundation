// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using OperationsDashboard.App;
using OperationsDashboard.Controls;

namespace RPF.Validation.DecoratorContent;

/// <summary>Observes generated content and real notifying dashboard text.</summary>
internal static partial class Program
{
    /// <summary>The fixed catalog width.</summary>
    private const int CatalogWidth = 900;

    /// <summary>The fixed catalog height.</summary>
    private const int CatalogHeight = 1700;

    /// <summary>The bounded actual model size.</summary>
    private const int SensorCount = 8;

    /// <summary>The bounded materialized row count.</summary>
    private const int RowCount = 3;

    /// <summary>Runs the actual SDK-generated sample scene.</summary>
    /// <param name="directory">The fresh output directory.</param>
    /// <returns>Zero on actual success.</returns>
    private static int RunSample(string directory)
    {
        RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
        var window = new global::DecoratorContent.MainWindow();
        try
        {
            window.Show();
            Layout(window, window.Width, window.Height);
            Require(window.VerifyContent(), "Generated sample ownership or mixed-text order failed.");
            Require(
                window.FindName("ImplicitFrame") is UIElement first && Positive(first) && window.FindName("ExplicitFrame") is UIElement second && Positive(second),
                "The actual single-child frames have empty arranged bounds.");
            var themeFrame = window.FindName("ImplicitFrame") as Border ?? throw new InvalidOperationException("Missing sample theme frame.");
            var themeObservation = ObserveThemeUpdate(themeFrame, window.Theme, window.Theme.SetAccent, () => window.Theme.ValueRequests, directory, "sample");
            var image = RasterCapture.Capture(window, Path.Combine(directory, "sample.png"));
            WriteReceipt(
                Path.Combine(directory, "sample.json"),
                new
                {
                    image,
                    ownerThread = Environment.CurrentManagedThreadId,
                    contentVerified = true,
                    window.ContentPreparedBeforeMeasure,
                    window.NamesPreparedBeforeMeasure,
                    window.ThemePreparedBeforeMeasure,
                    themeObservation,
                    themeUpdates = window.Theme.AccentUpdates,
                });
            return 0;
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Observes actual model inheritance, notification, owner thread and focused pixel change.</summary>
    /// <param name="directory">The fresh output directory.</param>
    /// <returns>Zero on actual success.</returns>
    private static int RunDashboard(string directory)
    {
        RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
        var model = new DashboardViewModel(SensorCount, RowCount);
        var catalog = new ControlCatalog { DataContext = model };
        Require(catalog.VerifyThemeResources(), "The actual classed dictionary resources failed before measure.");
        VerifyDashboardBeforeMeasure(catalog, model);
        var namesBefore = catalog.VerifyGeneratedNamesBeforeMeasure();
        Require(namesBefore, DescribeNames(catalog));
        var metadataBefore = DescribeDashboardMetadata(catalog, model);
        Layout(catalog, CatalogWidth, CatalogHeight);
        var text = catalog.FindName("CatalogDecoratorContext") as TextBlock ?? throw new InvalidOperationException("Missing bound text.");
        var frame = catalog.FindName("CatalogDecoratorFrame") as Border ?? throw new InvalidOperationException("Missing frame.");
        Require(catalog.VerifyDecoratorContent() && ReferenceEquals(text.DataContext, model), "Real catalog ownership or nonnull model identity failed.");
        Require(text.Text == model.OperatorSummary, "Initial actual binding text failed.");
        Require(Positive(text) && Positive(frame), "The actual bound descendants have empty arranged bounds.");
        var beforeText = text.Text;
        var beforePath = Path.Combine(directory, "dashboard-frame-before.png");
        _ = RasterCapture.Capture(frame, beforePath);
        var userControlBefore = CaptureDashboardUserControl(catalog, model, directory, "before");
        var owner = Environment.CurrentManagedThreadId;
        var (notifications, notificationThread) = MutateOperator(model);
        Layout(catalog, CatalogWidth, CatalogHeight);
        Require(notifications == 1 && notificationThread == owner, "The actual model notification did not run once on its owner.");
        Require(text.Text == model.OperatorSummary && text.Text != beforeText, "The real binding did not update after notification.");
        Require(Positive(text) && Positive(frame), "The updated bound descendants have empty arranged bounds.");
        var afterPath = Path.Combine(directory, "dashboard-frame-after.png");
        _ = RasterCapture.Capture(frame, afterPath);
        var changed = RasterCapture.Compare(beforePath, afterPath);
        Require(changed > 0, "The focused real pixels did not change after the bound edit.");
        var userControlAfter = CaptureDashboardUserControl(catalog, model, directory, "after");
        var userControlChanged = RasterCapture.Compare(userControlBefore, userControlAfter);
        Require(userControlChanged > 0, "The inherited UserControl binding produced no focused pixel change.");
        var themeObservation = ObserveThemeUpdate(frame, catalog.Theme, catalog.Theme.SetAccent, () => catalog.Theme.ValueRequests, directory, "dashboard");
        var image = RasterCapture.Capture(catalog, Path.Combine(directory, "dashboard.png"));
        var metadataAfter = DescribeDashboardMetadata(catalog, model);
        WriteReceipt(
            Path.Combine(directory, "dashboard.json"),
            new
            {
                image,
                beforeText,
                text.Text,
                notifications,
                owner,
                notificationThread,
                changed,
                userControlChanged,
                metadataBefore,
                metadataAfter,
                namesBefore,
                themeObservation,
                themeUpdates = catalog.Theme.AccentUpdates,
            });
        return 0;
    }

    /// <summary>Performs one real notifying model edit and detaches its temporary observer.</summary>
    /// <param name="model">The actual shared model.</param>
    /// <returns>The real notification count and delivery thread.</returns>
    private static (int Count, int Thread) MutateOperator(DashboardViewModel model)
    {
        var notificationThread = 0;
        var notifications = 0;
        PropertyChangedEventHandler observer = (_, args) =>
        {
            if (args.PropertyName != nameof(DashboardViewModel.OperatorSummary))
            {
                return;
            }

            notifications++;
            notificationThread = Environment.CurrentManagedThreadId;
        };
        model.PropertyChanged += observer;
        try
        {
            model.OperatorName = "Decorator recovery operator";
        }
        finally
        {
            model.PropertyChanged -= observer;
        }

        return (notifications, notificationThread);
    }

    /// <summary>Describes the current name and binding observations for a failed pre-layout check.</summary>
    /// <param name="catalog">The generated catalog.</param>
    /// <returns>Details for diagnosing a failed check.</returns>
    private static string DescribeNames(ControlCatalog catalog)
    {
        var frame = catalog.FindName("CatalogUserControlFrame") as Border;
        var source = catalog.FindName("CatalogUserControlContext") as TextBlock;
        var target = catalog.FindName("CatalogDecoratorContext") as TextBlock;
        var visual = frame is null ? null : System.Windows.Media.VisualTreeHelper.GetParent(frame);
        return $"Generated names or forward binding failed: root={ReferenceEquals(catalog.FindName("CatalogRoot"), catalog)}, " +
            $"frame={frame is not null}, visual={visual?.GetType().Name ?? "null"}, source={source?.Text}, target={target?.Text}.";
    }

    /// <summary>Checks actual finite positive arranged dimensions.</summary>
    /// <param name="element">The actual descendant.</param>
    /// <returns>Whether its actual rendered dimensions are usable.</returns>
    private static bool Positive(UIElement element) => double.IsFinite(element.RenderSize.Width) &&
        double.IsFinite(element.RenderSize.Height) && element.RenderSize.Width > 0 && element.RenderSize.Height > 0;

    /// <summary>Requests ordinary layout without manual invalidation.</summary>
    /// <param name="element">The actual root.</param>
    /// <param name="width">The offered width.</param>
    /// <param name="height">The offered height.</param>
    private static void Layout(UIElement element, double width, double height)
    {
        element.Measure(new(width, height));
        element.Arrange(new(0, 0, width, height));
        element.UpdateLayout();
        Require(element.IsMeasureValid && element.IsArrangeValid, $"Real layout did not complete: measure={element.IsMeasureValid}, arrange={element.IsArrangeValid}, size={element.RenderSize}.");
    }
}
