// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Supplies the owner's state to the linked production launcher.</summary>
public sealed partial class MainWindow : System.Windows.Window, IDisposable
{
    /// <summary>The tracked auxiliary windows.</summary>
    private readonly List<System.Windows.Window> _views = [];

    /// <summary>The owner's disposal state.</summary>
    private int _closed;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    /// <param name="sensorCount">The telemetry sensor count.</param>
    /// <param name="startLiveService">The unused service switch matching the sample.</param>
    internal MainWindow(int sensorCount, bool startLiveService)
    {
        _ = startLiveService;
        ViewModel = new(sensorCount);
    }

    /// <summary>Gets the shared telemetry model.</summary>
    internal DashboardViewModel ViewModel { get; }

    /// <summary>Gets tracked children.</summary>
    internal IReadOnlyList<System.Windows.Window> LiveViews => _views;

    /// <summary>Closes tracked child windows and prevents further launches.</summary>
    public void Dispose()
    {
        _ = Interlocked.Exchange(ref _closed, 1);
        foreach (var view in _views.ToArray())
        {
            view.Close();
        }

        _views.Clear();
    }

    /// <summary>Adds a non-telemetry window to exercise the original guard regression.</summary>
    /// <param name="window">The auxiliary window.</param>
    internal void AddAuxiliaryWindow(System.Windows.Window window) => _views.Add(window);

    /// <summary>Removes a closed child using the same handler as the sample.</summary>
    /// <param name="sender">The child.</param>
    /// <param name="e">The close notification.</param>
    private void AuxiliaryClosed(object? sender, EventArgs e)
    {
        if (sender is not System.Windows.Window window)
        {
            return;
        }

        _ = _views.Remove(window);
    }
}
