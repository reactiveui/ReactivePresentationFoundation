// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Exercises the actual dashboard controller with headless window adapters.</summary>
public sealed class DashboardWindowTests
{
    /// <summary>The three telemetry windows.</summary>
    private const int LiveViewCount = 3;

    /// <summary>Opening twice preserves existing live windows and their shared model.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpenLiveViewsIsIdempotentAndSharesTheModel()
    {
        using var dashboard = new MainWindow(1, startLiveService: false);
        dashboard.OpenLiveViews();
        var original = new List<System.Windows.Window>(dashboard.LiveViews);
        dashboard.OpenLiveViews();
        await Assert.That(dashboard.LiveViews.Count).IsEqualTo(LiveViewCount);
        for (var index = 0; index < original.Count; index++)
        {
            var view = original[index];
            await Assert.That(ReferenceEquals(dashboard.LiveViews[index], view)).IsTrue();
            await Assert.That(ReferenceEquals(view.Owner, dashboard)).IsTrue();
            await Assert.That(ReferenceEquals(view.DataContext, dashboard.ViewModel)).IsTrue();
        }
    }

    /// <summary>Closing one live window recreates only that window.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpenLiveViewsRecreatesOnlyMissingWindow()
    {
        using var dashboard = new MainWindow(1, startLiveService: false);
        dashboard.OpenLiveViews();
        var original = new List<System.Windows.Window>(dashboard.LiveViews);
        var fleet = original[0];
        fleet.Close();
        dashboard.OpenLiveViews();
        await Assert.That(dashboard.LiveViews.Count).IsEqualTo(LiveViewCount);
        for (var index = 1; index < original.Count; index++)
        {
            await Assert.That(ReferenceEquals(dashboard.LiveViews[index - 1], original[index])).IsTrue();
        }

        var replacement = dashboard.LiveViews[LiveViewCount - 1];
        await Assert.That(replacement is FleetWindow).IsTrue();
        await Assert.That(ReferenceEquals(replacement, fleet)).IsFalse();
    }

    /// <summary>Auxiliary labs cannot block live windows, and disposal prevents reopening.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherAuxiliaryWindowDoesNotBlockLiveViewsAndDisposalStopsReopening()
    {
        using var dashboard = new MainWindow(1, startLiveService: false);
        var auxiliary = new System.Windows.Window();
        dashboard.AddAuxiliaryWindow(auxiliary);
        dashboard.OpenLiveViews();
        await Assert.That(dashboard.LiveViews.Count).IsEqualTo(LiveViewCount + 1);
        await Assert.That(ReferenceEquals(dashboard.LiveViews[0], auxiliary)).IsTrue();
        dashboard.Dispose();
        dashboard.OpenLiveViews();
        await Assert.That(dashboard.LiveViews.Count).IsEqualTo(0);
    }

    /// <summary>A synchronous close during Show prevents the remaining child launches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalDuringShowStopsRemainingLaunches()
    {
        using var dashboard = new MainWindow(1, startLiveService: false);
        var launches = 0;
        System.Windows.Window.OnShow.Value = _ =>
        {
            launches++;
            dashboard.Dispose();
        };
        try
        {
            dashboard.OpenLiveViews();
            await Assert.That(launches).IsEqualTo(1);
            await Assert.That(dashboard.LiveViews.Count).IsEqualTo(0);
        }
        finally
        {
            System.Windows.Window.OnShow.Value = null;
        }
    }
}
