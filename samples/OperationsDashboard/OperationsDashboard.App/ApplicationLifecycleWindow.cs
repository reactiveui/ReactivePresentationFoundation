// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace OperationsDashboard.App;

/// <summary>Observes live application notifications without initiating session termination.</summary>
internal sealed class ApplicationLifecycleWindow : Window
{
    /// <summary>The exit code requested by the demonstration button.</summary>
    private const int DemonstrationExitCode = 42;

    /// <summary>The maximum number of retained event entries.</summary>
    private const int MaximumEntries = 100;

    /// <summary>The initial window width.</summary>
    private const double InitialWidth = 760;

    /// <summary>The initial window height.</summary>
    private const double InitialHeight = 500;

    /// <summary>The outer panel margin.</summary>
    private const double PanelMargin = 20;

    /// <summary>The heading font size.</summary>
    private const double HeadingFontSize = 22;

    /// <summary>The event log heading font size.</summary>
    private const double LogHeadingFontSize = 16;

    /// <summary>The larger spacing between sections.</summary>
    private const double SectionSpacing = 12;

    /// <summary>The smaller spacing between related elements.</summary>
    private const double ElementSpacing = 8;

    /// <summary>The application whose events are observed.</summary>
    private readonly Application? _application;

    /// <summary>The retained event entries.</summary>
    private readonly Queue<string> _entries = new();

    /// <summary>The button that requests application shutdown.</summary>
    private readonly Button _exitWithCode = new() { Content = "Exit application with code 42", HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 0, SectionSpacing) };

    /// <summary>The visible event transcript.</summary>
    private readonly TextBlock _transcript = new() { TextWrapping = TextWrapping.Wrap };

    /// <summary>The current subscription and event status.</summary>
    private readonly TextBlock _status = new() { Margin = new(0, ElementSpacing, 0, SectionSpacing), TextWrapping = TextWrapping.Wrap };

    /// <summary>The clock used to timestamp event entries.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="ApplicationLifecycleWindow"/> class.</summary>
    internal ApplicationLifecycleWindow()
        : this(TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ApplicationLifecycleWindow"/> class with a clock.</summary>
    /// <param name="timeProvider">The clock used to timestamp event entries.</param>
    internal ApplicationLifecycleWindow(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
        Title = "Application lifecycle";
        Width = InitialWidth;
        Height = InitialHeight;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new(PanelMargin) };
        _ = panel.Children.Add(new TextBlock { Text = "Application lifecycle", FontSize = HeadingFontSize });
        _ = panel.Children.Add(new TextBlock
        {
            Text = "Switch to another application and return to observe Activated and Deactivated. " +
                "Moving between dashboard windows keeps the application active. " +
                "SessionEnding displays the operating system's reason if received; " +
                "this workspace does not request operating-system logout or shutdown and does not cancel the event.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new(0, SectionSpacing, 0, 0),
        });
        _ = panel.Children.Add(_status);
        _ = panel.Children.Add(new TextBlock
        {
            Text = "Exit with code 42 closes the entire showcase. " +
                "Launch it from a terminal to inspect the process exit code.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new(0, 0, 0, ElementSpacing),
        });
        _ = panel.Children.Add(_exitWithCode);
        _ = panel.Children.Add(new TextBlock { Text = "Live event log (latest 100 events)", FontSize = LogHeadingFontSize });
        _ = panel.Children.Add(_transcript);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        _application = Application.Current;
        _exitWithCode.IsEnabled = _application is not null;
        _exitWithCode.Click += ExitWithCode;
        if (_application is not null)
        {
            _application.Activated += ApplicationActivated;
            _application.Deactivated += ApplicationDeactivated;
            _application.SessionEnding += ApplicationSessionEnding;
            IsSubscribed = true;
        }

        _status.Text = IsSubscribed ? "Listening to Application.Current. Waiting for live events." : "Application.Current is unavailable.";
        Closed += WindowClosed;
    }

    /// <summary>Gets a value indicating whether application event handlers are attached.</summary>
    internal bool IsSubscribed { get; private set; }

    /// <summary>Gets the total number of observed events.</summary>
    internal int EventCount { get; private set; }

    /// <summary>Gets the retained event entries.</summary>
    internal IReadOnlyCollection<string> Entries => _entries;

    /// <summary>Records application activation.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private void ApplicationActivated(object? sender, EventArgs e) => Record("Activated");

    /// <summary>Records application deactivation.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private void ApplicationDeactivated(object? sender, EventArgs e) => Record("Deactivated");

    /// <summary>Records the operating system session ending reason.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The session ending arguments.</param>
    private void ApplicationSessionEnding(object? sender, SessionEndingCancelEventArgs e) => Record($"SessionEnding: {e.ReasonSessionEnding}");

    /// <summary>Requests application shutdown with the demonstration exit code.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The routed event arguments.</param>
    private void ExitWithCode(object sender, RoutedEventArgs e) => _application?.Shutdown(DemonstrationExitCode);

    /// <summary>Appends an event to the bounded transcript.</summary>
    /// <param name="message">The event description.</param>
    private void Record(string message)
    {
        EventCount++;
        if (_entries.Count == MaximumEntries)
        {
            _ = _entries.Dequeue();
        }

        _entries.Enqueue($"{_timeProvider.GetLocalNow().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)}  {message}");
        _transcript.Text = string.Join(Environment.NewLine, _entries);
        _status.Text = $"Listening to Application.Current. Received {EventCount} events; showing latest {_entries.Count}.";
    }

    /// <summary>Detaches handlers when the window closes.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private void WindowClosed(object? sender, EventArgs e)
    {
        if (_application is not null && IsSubscribed)
        {
            _application.Activated -= ApplicationActivated;
            _application.Deactivated -= ApplicationDeactivated;
            _application.SessionEnding -= ApplicationSessionEnding;
            IsSubscribed = false;
        }

        _exitWithCode.Click -= ExitWithCode;
        Closed -= WindowClosed;
    }
}
