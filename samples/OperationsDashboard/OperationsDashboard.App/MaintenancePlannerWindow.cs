using OperationsDashboard.DataService;
using Calendar = System.Windows.Controls.Calendar;

namespace OperationsDashboard.App;

/// <summary>Composes standard WPF date controls and actions into an offline maintenance planner.</summary>
public sealed class MaintenancePlannerWindow : Window
{
    private readonly MaintenanceSchedule _schedule = new();
    private readonly ListBox _days = new();
    private readonly ListBox _reservations = new();
    private readonly Calendar _calendar = new();
    private readonly DatePicker _datePicker = new() { Tag = "PlannerDatePicker" };
    private bool _syncingDates;
    private bool _frenchRightToLeft;
    private readonly Button _calendarLanguage = new() { Tag = "PlannerCalendarLanguage", Content = "Show French right-to-left calendar", Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(8) };
    private readonly Button _next = new() { Content = new TextBlock { Text = "Next free day", Foreground = Brushes.Black }, Margin = new Thickness(0, 8, 8, 8), Padding = new Thickness(8) };
    private readonly Button _cancel = new() { Content = new TextBlock { Text = "Cancel highlighted reservation", Foreground = Brushes.Black }, Margin = new Thickness(0, 8, 0, 8), Padding = new Thickness(8) };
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
        ConfigureDateControls();
        panel.Children.Add(new TextBlock { Text = "Calendar and date picker:", Foreground = Brushes.Black });
        panel.Children.Add(_calendar);
        _calendarLanguage.Click += ToggleCalendarLanguage;
        panel.Children.Add(_calendarLanguage);
        panel.Children.Add(new TextBlock { Text = "Select the calendar heading twice to see the decade view.", Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(_datePicker);
        var frenchDates = new StackPanel { Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr-FR"), Margin = new Thickness(0, 8, 0, 8) };
        frenchDates.Children.Add(new TextBlock { Text = "French date format (inherited language):", Foreground = Brushes.Black });
        var frenchPicker = new DatePicker { Tag = "FrenchDatePicker" };
        frenchDates.Children.Add(frenchPicker);
        panel.Children.Add(frenchDates);
        frenchPicker.SelectedDate = new DateTime(2026, 11, 12);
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
        _next.Click += SelectNextFreeDay;
        actions.Children.Add(_next);
        _cancel.Click += CancelSelected;
        actions.Children.Add(_cancel);
        panel.Children.Add(actions);
        panel.Children.Add(new TextBlock { Text = "Reserved days (one maintenance slot per day):", Foreground = Brushes.Black });
        panel.Children.Add(new ScrollViewer { Height = 130, Content = _reservations, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        _reservations.SelectionChanged += ReservationSelectionChanged;
        panel.Children.Add(_status);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _days.SelectedIndex = 0;
        RefreshSelection();
    }

    private void DaySelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_syncingDates)
        {
            _syncingDates = true;
            try
            {
                var date = (_days.SelectedItem as ListBoxItem)?.Tag is DateOnly selected ? selected.ToDateTime(TimeOnly.MinValue) : (DateTime?)null;
                _calendar.SelectedDate = date;
                _datePicker.SelectedDate = date;
            }
            finally
            {
                _syncingDates = false;
            }
        }

        RefreshSelection();
    }

    private void ToggleCalendarLanguage(object sender, RoutedEventArgs e)
    {
        _frenchRightToLeft = !_frenchRightToLeft;
        if (_frenchRightToLeft)
        {
            _calendar.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr-FR");
            _calendar.FlowDirection = FlowDirection.RightToLeft;
        }
        else
        {
            _calendar.ClearValue(LanguageProperty);
            _calendar.ClearValue(FlowDirectionProperty);
        }

        // CalendarItem refreshes its labels on a mode change, not on Language alone.
        var mode = _calendar.DisplayMode;
        _calendar.DisplayMode = mode == CalendarMode.Year ? CalendarMode.Month : CalendarMode.Year;
        _calendar.DisplayMode = mode;
        _calendarLanguage.Content = _frenchRightToLeft ? "Restore calendar language and direction" : "Show French right-to-left calendar";
    }

    private void ConfigureDateControls()
    {
        var start = _schedule.Start.ToDateTime(TimeOnly.MinValue);
        var end = _schedule.End.ToDateTime(TimeOnly.MinValue);
        var blackoutStart = _schedule.BlackoutStart.ToDateTime(TimeOnly.MinValue);
        var blackoutEnd = _schedule.BlackoutEnd.ToDateTime(TimeOnly.MinValue);
        _calendar.DisplayDateStart = start;
        _calendar.DisplayDateEnd = end;
        _calendar.DisplayDate = start;
        _calendar.BlackoutDates.Add(new(blackoutStart, blackoutEnd));
        _datePicker.DisplayDateStart = start;
        _datePicker.DisplayDateEnd = end;
        _datePicker.DisplayDate = start;
        _datePicker.BlackoutDates.Add(new(blackoutStart, blackoutEnd));
        _calendar.SelectedDatesChanged += CalendarSelectionChanged;
        _datePicker.SelectedDateChanged += DatePickerSelectionChanged;
    }

    private void CalendarSelectionChanged(object? sender, SelectionChangedEventArgs e) => SelectDate(_calendar.SelectedDate);

    private void DatePickerSelectionChanged(object? sender, SelectionChangedEventArgs e) => SelectDate(_datePicker.SelectedDate);

    private void SelectDate(DateTime? value)
    {
        if (_syncingDates)
        {
            return;
        }

        if (value is not DateTime date)
        {
            _days.SelectedIndex = -1;
            return;
        }

        var selected = DateOnly.FromDateTime(date);
        if (!_schedule.IsAvailable(selected))
        {
            return;
        }

        _days.SelectedIndex = selected.DayNumber - _schedule.Start.DayNumber;
    }

    private void ReservationSelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshSelection();

    private void SelectNextFreeDay(object sender, RoutedEventArgs e)
    {
        var selected = (_days.SelectedItem as ListBoxItem)?.Tag as DateOnly?;
        if (_schedule.FindNextFreeDay(selected?.AddDays(1) ?? _schedule.Start) is DateOnly date)
        {
            _days.SelectedIndex = date.DayNumber - _schedule.Start.DayNumber;
            (_days.SelectedItem as ListBoxItem)?.BringIntoView();
        }
    }

    private void RefreshSelection()
    {
        var selected = (_days.SelectedItem as ListBoxItem)?.Tag as DateOnly?;
        _reserve.IsEnabled = selected.HasValue && _schedule.IsAvailable(selected.Value) && !_schedule.Reservations.Contains(selected.Value);
        _next.IsEnabled = _schedule.FindNextFreeDay(selected?.AddDays(1) ?? _schedule.Start).HasValue;
        _cancel.IsEnabled = _reservations.SelectedItem is ListBoxItem;
        _status.Text = (selected.HasValue ? $"Selected {selected.Value.ToString("D", CultureInfo.CurrentCulture)}. " : "Choose a day to reserve. ") + $"{_schedule.Reservations.Count} reservation(s); {_schedule.RemainingSlots} free slot(s).";
    }

    private void ReserveSelected(object sender, RoutedEventArgs e)
    {
        if ((_days.SelectedItem as ListBoxItem)?.Tag is not DateOnly date || !_schedule.Reserve(date))
        {
            return;
        }

        RefreshReservations();
        RefreshSelection();
    }

    private void CancelSelected(object sender, RoutedEventArgs e)
    {
        if ((_reservations.SelectedItem as ListBoxItem)?.Tag is DateOnly date && _schedule.Cancel(date))
        {
            RefreshReservations();
            RefreshSelection();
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
