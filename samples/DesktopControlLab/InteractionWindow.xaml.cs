// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace DesktopControlLab;

/// <summary>Exercises desktop controls through bounded, interactive commands.</summary>
public partial class MainWindow : Window
{
    /// <summary>The number of updates in each scheduled run.</summary>
    private const int RunLength = 120;

    /// <summary>The maximum number of visible activity rows.</summary>
    private const int RowLimit = 24;

    /// <summary>Stores the status presentation.</summary>
    private readonly TextBlock _status = new() { Text = "Ready. Drag the divider, hold a button, or start a short run.", TextWrapping = TextWrapping.Wrap };

    /// <summary>Stores the repeat command result.</summary>
    private readonly TextBlock _counter = new() { Text = "Actions: 0", FontSize = 22 };

    /// <summary>Stores the bounded activity list.</summary>
    private readonly StackPanel _activity = new();

    /// <summary>Stores the pane geometry.</summary>
    private readonly Grid _panes = new();

    /// <summary>Stores the scheduled run timer.</summary>
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(32) };

    /// <summary>Stores the performance clock.</summary>
    private readonly Stopwatch _clock = new();

    /// <summary>Stores the independent help surface.</summary>
    private readonly ToolTip _help = new() { Content = "Hold the repeat button to add actions. Drag the divider to resize both panes." };

    /// <summary>Stores the independent message surface.</summary>
    private readonly Popup _message = new() { StaysOpen = true };

    /// <summary>Stores the current action count.</summary>
    private int _actions;

    /// <summary>Stores the current update count.</summary>
    private int _step;

    /// <summary>Stores whether the current run allocates activity rows.</summary>
    private bool _memoryRun;

    /// <summary>Stores the current background generation.</summary>
    private int _generation;

    /// <summary>Stores the completed window state for background callbacks.</summary>
    private int _closed;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        Content = CreateContents();
        _timer.Tick += AdvanceRun;
        Closed += EndSession;
    }

    /// <summary>Adds an action through a button command.</summary>
    private void AddAction() => _counter.Text = string.Create(CultureInfo.InvariantCulture, $"Actions: {++_actions}");

    /// <summary>Starts a bounded scheduled run.</summary>
    /// <param name="memoryRun">Whether to exercise activity-row replacement.</param>
    private void StartRun(bool memoryRun)
    {
        StopRuns();
        _step = 0;
        _memoryRun = memoryRun;
        _clock.Restart();
        _timer.Start();
    }

    /// <summary>Updates visible controls and stops after the configured run length.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="args">The tick event.</param>
    private void AdvanceRun(object? sender, EventArgs args)
    {
        const int WeightCycle = 10;
        _step++;
        _panes.ColumnDefinitions[0].Width = new(1 + ((_step % WeightCycle) / (double)WeightCycle), GridUnitType.Star);
        AddAction();
        if (_memoryRun)
        {
            AddActivity(string.Create(CultureInfo.InvariantCulture, $"Activity row {_step}"));
        }

        UpdateLayout();
        _status.Text = string.Create(CultureInfo.InvariantCulture, $"Update {_step}/{RunLength} · {_clock.Elapsed.TotalMilliseconds:F0} ms · {GC.GetTotalMemory(false) / 1024:N0} KB managed memory");
        if (_step >= RunLength)
        {
            _timer.Stop();
            _clock.Stop();
            _status.Text += " · Complete";
        }
    }

    /// <summary>Produces a fixed number of updates away from the presentation thread.</summary>
    private void StartBackgroundRun()
    {
        const int UpdateCount = 64;
        StopRuns();
        var generation = Volatile.Read(ref _generation);
        _ = Task.Run(() =>
        {
            for (var index = 1; index <= UpdateCount; index++)
            {
                if (Volatile.Read(ref _closed) != 0 || generation != Volatile.Read(ref _generation))
                {
                    break;
                }

                var update = index;
                _ = Dispatcher.BeginInvoke((Action)(() => ApplyBackgroundUpdate(generation, update, UpdateCount)));
            }
        });
    }

    /// <summary>Applies background results on the owning presentation thread.</summary>
    /// <param name="generation">The run generation.</param>
    /// <param name="update">The update number.</param>
    /// <param name="total">The bounded update count.</param>
    private void ApplyBackgroundUpdate(int generation, int update, int total)
    {
        if (Volatile.Read(ref _closed) != 0 || generation != Volatile.Read(ref _generation))
        {
            return;
        }

        AddAction();
        AddActivity(string.Create(CultureInfo.InvariantCulture, $"Background result {update}"));
        _status.Text = string.Create(CultureInfo.InvariantCulture, $"Background updates {update}/{total}");
    }

    /// <summary>Replaces old rows instead of retaining an unbounded history.</summary>
    /// <param name="text">The row text.</param>
    private void AddActivity(string text)
    {
        if (_activity.Children.Count == RowLimit)
        {
            _activity.Children.RemoveAt(0);
        }

        _activity.Children.Add(new TextBlock { Text = text });
    }

    /// <summary>Stops scheduled work and invalidates queued background results.</summary>
    private void StopRuns()
    {
        _timer.Stop();
        _clock.Stop();
        Interlocked.Increment(ref _generation);
        _status.Text = "Ready. Runs are limited and can be stopped at any time.";
    }

    /// <summary>Closes transient surfaces and stops work when the window closes.</summary>
    /// <param name="sender">The completed window.</param>
    /// <param name="args">The close event.</param>
    private void EndSession(object? sender, EventArgs args)
    {
        Interlocked.Exchange(ref _closed, 1);
        try
        {
            CloseMediaLab();
        }
        finally
        {
            StopRuns();
            _help.IsOpen = false;
            _message.IsOpen = false;
            _timer.Tick -= AdvanceRun;
            Closed -= EndSession;
        }
    }
}
