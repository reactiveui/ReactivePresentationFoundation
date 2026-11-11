using OperationsDashboard.DataService;

namespace OperationsDashboard.App;

/// <summary>Composes standard WPF lists and actions into an offline maintenance planner.</summary>
public sealed class MaintenancePlannerWindow : Window
{
    private readonly MaintenanceSchedule _schedule = new();
    private readonly ListBox _days = new();
    private readonly ListBox _reservations = new();
    private readonly TextBlock _status = new() { Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button _reserve = new() { Content = new TextBlock { Text = "Reserve selected day", Foreground = Brushes.Black }, Margin = new Thickness(0, 8, 8, 8), Padding = new Thickness(8) };

    /// <summary>Initializes the finite November 2026 planning scene.</summary>
    public MaintenancePlannerWindow()
    {
        Title = "Nexus Operations · maintenance planner";
        Width = 640;
        Height = 700;
        Background = Brushes.WhiteSmoke;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Maintenance planning", Foreground = Brushes.Black, FontSize = 24 });
        panel.Children.Add(new TextBlock { Text = "Offline November 2026 demonstration. Production outage: 14–16 November. Unavailable days are disabled.", Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Select a maintenance day:", Foreground = Brushes.Black });
        for (var date = _schedule.Start; date <= _schedule.End; date = date.AddDays(1))
        {
            var available = _schedule.IsAvailable(date);
            _days.Items.Add(new ListBoxItem
            {
                Tag = date,
                IsEnabled = available,
                Content = new TextBlock { Text = date.ToString("D", CultureInfo.CurrentCulture) + (available ? string.Empty : " · production outage"), Foreground = available ? Brushes.Black : Brushes.Gray },
            });
        }

        _days.SelectionChanged += DaySelectionChanged;
        panel.Children.Add(new ScrollViewer { Height = 260, Content = _days, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var actions = new WrapPanel();
        _reserve.Click += ReserveSelected;
        actions.Children.Add(_reserve);
        var cancel = new Button { Content = new TextBlock { Text = "Cancel highlighted reservation", Foreground = Brushes.Black }, Margin = new Thickness(0, 8, 0, 8), Padding = new Thickness(8) };
        cancel.Click += CancelSelected;
        actions.Children.Add(cancel);
        panel.Children.Add(actions);
        panel.Children.Add(new TextBlock { Text = "Reserved days (one maintenance slot per day):", Foreground = Brushes.Black });
        panel.Children.Add(new ScrollViewer { Height = 130, Content = _reservations, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        panel.Children.Add(_status);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _days.SelectedIndex = 0;
        RefreshSelection();
    }

    private void DaySelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshSelection();

    private void RefreshSelection()
    {
        var selected = (_days.SelectedItem as ListBoxItem)?.Tag as DateOnly?;
        _reserve.IsEnabled = selected.HasValue && _schedule.IsAvailable(selected.Value) && !_schedule.Reservations.Contains(selected.Value);
        _status.Text = selected.HasValue ? $"Selected {selected.Value.ToString("D", CultureInfo.CurrentCulture)}. {_schedule.Reservations.Count} reservation(s)." : "Choose a day to reserve.";
    }

    private void ReserveSelected(object sender, RoutedEventArgs e)
    {
        if ((_days.SelectedItem as ListBoxItem)?.Tag is not DateOnly date || !_schedule.Reserve(date))
        {
            return;
        }

        RefreshReservations();
        RefreshSelection();
        _status.Text = "Maintenance reserved. Select another day or cancel a highlighted reservation.";
    }

    private void CancelSelected(object sender, RoutedEventArgs e)
    {
        if ((_reservations.SelectedItem as ListBoxItem)?.Tag is DateOnly date && _schedule.Cancel(date))
        {
            RefreshReservations();
            RefreshSelection();
            _status.Text = "Reservation cancelled. The day is available again.";
        }
    }

    private void RefreshReservations()
    {
        _reservations.Items.Clear();
        foreach (var date in _schedule.Reservations)
        {
            _reservations.Items.Add(new ListBoxItem { Tag = date, Content = new TextBlock { Text = date.ToString("D", CultureInfo.CurrentCulture), Foreground = Brushes.Black } });
        }
    }
}
