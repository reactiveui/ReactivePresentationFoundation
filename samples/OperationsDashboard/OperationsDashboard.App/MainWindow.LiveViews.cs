// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Launches the dashboard telemetry windows independently of other labs.</summary>
public sealed partial class MainWindow
{
    /// <summary>Opens each missing live telemetry view without replacing an existing view.</summary>
    public void OpenLiveViews()
    {
        OpenMissingLiveView(static () => new FleetWindow());
        OpenMissingLiveView(static () => new AlertsWindow());
        OpenMissingLiveView(static () => new ResourcesWindow());
    }

    /// <summary>Creates only the missing view while the owner remains active.</summary>
    /// <typeparam name="TWindow">The telemetry window type.</typeparam>
    /// <param name="createWindow">The window factory.</param>
    private void OpenMissingLiveView<TWindow>(Func<TWindow> createWindow)
        where TWindow : System.Windows.Window
    {
        if (Volatile.Read(ref _closed) != 0)
        {
            return;
        }

        foreach (var view in _views)
        {
            if (view is TWindow)
            {
                return;
            }
        }

        var window = createWindow();
        window.DataContext = ViewModel;
        window.Owner = this;
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
