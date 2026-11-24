// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
namespace OperationsDashboard.App;

/// <summary>Observes live application notifications without initiating session termination.</summary>
internal sealed class ApplicationLifecycleWindow : Window
{
    private const int MaximumEntries = 100;
    private readonly Application? _application;
    private readonly Queue<string> _entries = new();
    private readonly TextBlock _transcript = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _status = new() { Margin = new Thickness(0, 8, 0, 12), TextWrapping = TextWrapping.Wrap };

    internal ApplicationLifecycleWindow()
    {
        Title = "Application lifecycle";
        Width = 760;
        Height = 500;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Application lifecycle", FontSize = 22 });
        panel.Children.Add(new TextBlock
        {
            Text = "Switch to another application and return to observe Activated and Deactivated. Moving between dashboard windows keeps the application active. SessionEnding displays the operating system's reason if received; this workspace does not request logout or shutdown and does not cancel the event.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 12, 0, 0),
        });
        panel.Children.Add(_status);
        panel.Children.Add(new TextBlock { Text = "Live event log (latest 100 events)", FontSize = 16 });
        panel.Children.Add(_transcript);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        _application = Application.Current;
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

    internal bool IsSubscribed { get; private set; }

    internal int EventCount { get; private set; }

    internal IReadOnlyCollection<string> Entries => _entries;

    private void ApplicationActivated(object? sender, EventArgs e) => Record("Activated");

    private void ApplicationDeactivated(object? sender, EventArgs e) => Record("Deactivated");

    private void ApplicationSessionEnding(object? sender, SessionEndingCancelEventArgs e) => Record($"SessionEnding: {e.ReasonSessionEnding}");

    private void Record(string message)
    {
        EventCount++;
        if (_entries.Count == MaximumEntries)
        {
            _entries.Dequeue();
        }

        _entries.Enqueue($"{DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)}  {message}");
        _transcript.Text = string.Join(Environment.NewLine, _entries);
        _status.Text = $"Listening to Application.Current. Received {EventCount} events; showing latest {_entries.Count}.";
    }

    private void WindowClosed(object? sender, EventArgs e)
    {
        if (_application is not null && IsSubscribed)
        {
            _application.Activated -= ApplicationActivated;
            _application.Deactivated -= ApplicationDeactivated;
            _application.SessionEnding -= ApplicationSessionEnding;
            IsSubscribed = false;
        }

        Closed -= WindowClosed;
    }
}
