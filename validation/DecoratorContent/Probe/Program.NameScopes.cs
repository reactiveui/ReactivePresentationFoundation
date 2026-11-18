// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OperationsDashboard.Controls;

namespace RPF.Validation.DecoratorContent;

/// <summary>Observes the actual catalog's isolated namescope and its visible binding consumer.</summary>
internal static partial class Program
{
    /// <summary>The source-generated root alias that the isolated lab must preserve.</summary>
    private const string NameScopeRootAlias = "CatalogRoot";

    /// <summary>The existing generated catalog stack alias.</summary>
    private const string NameScopeStackAlias = "CatalogStack";

    /// <summary>The consumer's position in the actual fixed lab panel.</summary>
    private const int NameScopeConsumerIndex = 3;

    /// <summary>Bounds an independent wrong-thread getter observation.</summary>
    private const int NameScopeWorkerTimeoutSeconds = 5;

    /// <summary>Checks actual scope isolation, binding updates, owner access and focused raster changes.</summary>
    /// <param name="directory">The fresh output directory.</param>
    /// <returns>Zero only after all actual observations succeed.</returns>
    private static int RunNameScopes(string directory)
    {
        RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
        var first = new ControlCatalog();
        var second = new ControlCatalog();
        var panel = FindNameScopeLabPanel(first);
        var (firstBeforeMeasure, secondBeforeMeasure, independentText) = VerifyNameScopeInitialState(first, second, panel);
        var consumer = panel.Children[NameScopeConsumerIndex] as TextBlock ??
            throw new InvalidOperationException("The actual namescope consumer is absent.");
        var visualParent = VisualTreeHelper.GetParent(panel);
        var logicalParent = panel.Parent;
        Layout(first, CatalogWidth, CatalogHeight);
        Layout(second, CatalogWidth, CatalogHeight);
        Require(Positive(panel) && Positive(consumer), "The actual lab or bound consumer has no arranged area.");
        var beforeText = consumer.Text;
        Require(
            beforeText == first.NameScopeConsumerText && beforeText == independentText,
            "The initial actual consumer text is incoherent.");
        var beforePath = Path.Combine(directory, "namescope-lab-before.png");
        var afterPath = Path.Combine(directory, "namescope-lab-after.png");
        var restoredPath = Path.Combine(directory, "namescope-lab-restored.png");
        var initialDifferences = CaptureInitial(panel, directory, beforePath);
        Require(first.SwapNameScopeSource(), "Swapping the actual registered source failed.");
        Layout(first, CatalogWidth, CatalogHeight);
        var afterText = consumer.Text;
        Require(
            afterText == first.NameScopeConsumerText && afterText != beforeText,
            "The actual ElementName consumer did not follow the swapped registration.");
        Require(
            second.VerifyNameScopeLab() && second.NameScopeConsumerText == independentText,
            "Swapping one catalog changed its independent peer.");
        _ = RasterCapture.Capture(panel, afterPath);
        var changedPixels = RasterCapture.Compare(beforePath, afterPath);
        Require(changedPixels > 0, "Changing the registered source produced no visible consumer pixels.");
        Require(first.SwapNameScopeSource(), "Restoring the actual registered source failed.");
        Layout(first, CatalogWidth, CatalogHeight);
        var restoredText = consumer.Text;
        Require(restoredText == beforeText && first.VerifyNameScopeLab(), "The original consumer was not restored.");
        _ = RasterCapture.Capture(panel, restoredPath);
        var restoredDifferences = RasterCapture.Compare(beforePath, restoredPath);
        Require(initialDifferences == 0 && restoredDifferences == 0, $"Initial={initialDifferences}, restored={restoredDifferences} differing pixels.");
        var completion = VerifyNameScopeFinalState(first, second, panel, visualParent, logicalParent);
        WriteReceipt(Path.Combine(directory, "namescopes.json"), new
        {
            ownerThread = Environment.CurrentManagedThreadId,
            firstBeforeMeasure,
            secondBeforeMeasure,
            beforeText,
            afterText,
            restoredText,
            independentText,
            first.NameScopeSwapCount,
            changedPixels,
            restoredDifferences,
            parentsStable = completion.ParentsStable,
            wrongThreadFailure = completion.WrongThreadFailure,
        });
        return 0;
    }

    /// <summary>Compares repeated initial captures for stable pixels.</summary>
    /// <param name="panel">The arranged panel.</param>
    /// <param name="directory">The fresh output directory.</param>
    /// <param name="beforePath">The baseline capture path.</param>
    /// <returns>The number of differing pixels.</returns>
    private static int CaptureInitial(UIElement panel, string directory, string beforePath)
    {
        var initialPath = Path.Combine(directory, "namescope-lab-initial.png");
        _ = RasterCapture.Capture(panel, initialPath);
        _ = RasterCapture.Capture(panel, beforePath);
        return RasterCapture.Compare(initialPath, beforePath);
    }

    /// <summary>Checks prelayout scope isolation on two actual independent catalogs.</summary>
    /// <param name="first">The first real catalog.</param>
    /// <param name="second">Its independent peer.</param>
    /// <param name="panel">The first catalog's actual lab.</param>
    /// <returns>The initial observations retained in the receipt.</returns>
    private static (bool FirstBeforeMeasure, bool SecondBeforeMeasure, string IndependentText) VerifyNameScopeInitialState(
        ControlCatalog first,
        ControlCatalog second,
        StackPanel panel)
    {
        var firstBeforeMeasure = first.VerifyNameScopeLab();
        var secondBeforeMeasure = second.VerifyNameScopeLab();
        Require(firstBeforeMeasure && secondBeforeMeasure, "The real namescope labs failed before layout.");
        VerifyNameScopeCatalogRoots(first, second);
        var independentPanel = FindNameScopeLabPanel(second);
        Require(
            !ReferenceEquals(NameScope.GetNameScope(panel), NameScope.GetNameScope(independentPanel)),
            "Independent catalogs unexpectedly share a namescope.");
        return (firstBeforeMeasure, secondBeforeMeasure, second.NameScopeConsumerText);
    }

    /// <summary>Checks that isolated scopes preserve both generated catalog root aliases.</summary>
    /// <param name="first">The first real catalog.</param>
    /// <param name="second">Its independent peer.</param>
    private static void VerifyNameScopeCatalogRoots(ControlCatalog first, ControlCatalog second)
    {
        Require(
            ReferenceEquals(first.FindName(NameScopeRootAlias), first) && ReferenceEquals(second.FindName(NameScopeRootAlias), second),
            "The catalog root aliases changed.");
    }

    /// <summary>Checks ownership, thread access and aliases after all visible registration changes.</summary>
    /// <param name="first">The changed catalog.</param>
    /// <param name="second">Its independent peer.</param>
    /// <param name="panel">The attached lab panel.</param>
    /// <param name="visualParent">Its original visual owner.</param>
    /// <param name="logicalParent">Its original logical owner.</param>
    /// <returns>The observed ownership and access results.</returns>
    private static (bool ParentsStable, string? WrongThreadFailure) VerifyNameScopeFinalState(
        ControlCatalog first,
        ControlCatalog second,
        StackPanel panel,
        DependencyObject? visualParent,
        DependencyObject? logicalParent)
    {
        var parentsStable = ReferenceEquals(VisualTreeHelper.GetParent(panel), visualParent) && ReferenceEquals(panel.Parent, logicalParent);
        Require(parentsStable, "Focused rendering changed the lab's real ownership.");
        var wrongThreadFailure = ObserveNameScopeWrongThreadRead(first);
        Require(wrongThreadFailure is InvalidOperationException, "A foreign-thread consumer read was not rejected.");
        VerifyNameScopeCatalogRoots(first, second);
        return (parentsStable, wrongThreadFailure?.GetType().FullName);
    }

    /// <summary>Finds the explicitly scoped lab among the existing generated stack's actual children.</summary>
    /// <param name="catalog">The actual SDK-generated catalog.</param>
    /// <returns>The actual attached panel, without detaching or reparenting it.</returns>
    private static StackPanel FindNameScopeLabPanel(ControlCatalog catalog)
    {
        var stack = catalog.FindName(NameScopeStackAlias) as StackPanel ??
            throw new InvalidOperationException("The generated catalog stack alias is missing.");
        for (var index = stack.Children.Count - 1; index >= 0; index--)
        {
            if (stack.Children[index] is StackPanel panel && NameScope.GetNameScope(panel) is NameScope)
            {
                return panel;
            }
        }

        throw new InvalidOperationException("The actual catalog has no explicitly attached namescope lab.");
    }

    /// <summary>Attempts the actual consumer getter on a foreign thread without moving the control.</summary>
    /// <param name="catalog">The real owner-thread catalog.</param>
    /// <returns>The actual getter exception, if any.</returns>
    private static Exception? ObserveNameScopeWrongThreadRead(ControlCatalog catalog)
    {
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                _ = catalog.NameScopeConsumerText;
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        Require(worker.Join(TimeSpan.FromSeconds(NameScopeWorkerTimeoutSeconds)), "The foreign getter exceeded its bound.");
        return failure;
    }
}
