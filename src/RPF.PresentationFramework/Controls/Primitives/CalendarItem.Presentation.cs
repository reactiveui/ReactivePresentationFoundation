// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls.Primitives;

/// <summary>Composes the portable month, year and decade presentations.</summary>
public sealed partial class CalendarItem
{
    /// <summary>The number of weekday columns.</summary>
    private const int DaysPerWeek = 7;

    /// <summary>The number of generated day cells.</summary>
    private const int DayCount = 42;

    /// <summary>The number of Gregorian months.</summary>
    private const int MonthsPerYear = 12;

    /// <summary>The number of years in each decade page.</summary>
    private const int YearsPerDecade = 10;

    /// <summary>The offset of the final year within a decade.</summary>
    private const int LastYearOffset = YearsPerDecade - 1;

    /// <summary>The number of months in each decade page.</summary>
    private const int MonthsPerDecade = MonthsPerYear * YearsPerDecade;

    /// <summary>The largest supported Gregorian year.</summary>
    private const int MaximumYear = 9999;

    /// <summary>The last day of December.</summary>
    private const int LastDecemberDay = 31;

    /// <summary>The number of year-view rows.</summary>
    private const int YearRows = 3;

    /// <summary>The number of year-view columns.</summary>
    private const int YearColumns = 4;

    /// <summary>The default item inset.</summary>
    private const int BodyPadding = 4;

    /// <summary>The weekday title inset.</summary>
    private const int TitleMargin = 2;

    /// <summary>The minimum day and navigation cell width.</summary>
    private const double DayMinWidth = 22;

    /// <summary>The minimum day cell height.</summary>
    private const double DayMinHeight = 16;

    /// <summary>The minimum period cell width.</summary>
    private const double PeriodMinWidth = 40;

    /// <summary>The minimum period cell height.</summary>
    private const double PeriodMinHeight = 42;

    /// <summary>The named month grid in the current template.</summary>
    private Grid? _monthView;

    /// <summary>The named year grid in the current template.</summary>
    private Grid? _yearView;

    /// <summary>The named header in the current template.</summary>
    private Button? _headerButton;

    /// <summary>The named previous-page button in the current template.</summary>
    private Button? _previousButton;

    /// <summary>The named next-page button in the current template.</summary>
    private Button? _nextButton;

    /// <summary>The day that begins an extended selection.</summary>
    private DateOnly? _selectionAnchor;

    /// <summary>Registers a deferred template for the item and its inherited button defaults.</summary>
    static CalendarItem()
    {
        FocusableProperty.OverrideMetadata(typeof(CalendarItem), new FrameworkPropertyMetadata(false));
        DefaultControlStyle.Register(typeof(CalendarItem), Brushes.Black, template: CreateDefaultTemplate());
    }

    /// <summary>Updates named parts after the owner's date or selection changes.</summary>
    internal void UpdatePresentation()
    {
        var owner = Owner;
        if (owner is null)
        {
            return;
        }

        var date = DateOnly.FromDateTime(owner.DisplayDate);
        UpdateNavigation(date, owner);
        if (_monthView is not null)
        {
            _monthView.Visibility = owner.DisplayMode == CalendarMode.Month ? Visibility.Visible : Visibility.Collapsed;
            UpdateMonth(date, owner);
        }

        if (_yearView is null)
        {
            return;
        }

        _yearView.Visibility = owner.DisplayMode == CalendarMode.Month ? Visibility.Collapsed : Visibility.Visible;
        UpdateYear(date, owner);
    }

    /// <summary>Builds the named parts shared by the portable calendar presentations.</summary>
    /// <returns>The immutable item template definition.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border), "PART_Root");
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new Thickness(BodyPadding));
        var body = new FrameworkElementFactory(typeof(StackPanel));
        border.AppendChild(body);
        var header = new FrameworkElementFactory(typeof(DockPanel));
        var previous = CreateNavigationButton("PART_PreviousButton", "‹");
        previous.SetValue(DockPanel.DockProperty, Dock.Left);
        var next = CreateNavigationButton("PART_NextButton", "›");
        next.SetValue(DockPanel.DockProperty, Dock.Right);
        header.AppendChild(previous);
        header.AppendChild(next);
        header.AppendChild(CreateNavigationButton("PART_HeaderButton", string.Empty));
        body.AppendChild(header);
        body.AppendChild(new(typeof(Grid), "PART_MonthView"));
        body.AppendChild(new(typeof(Grid), "PART_YearView"));
        return new(typeof(CalendarItem)) { VisualTree = border };
    }

    /// <summary>Constructs a compact accessible text button in the template definition.</summary>
    /// <param name="name">The canonical template part name.</param>
    /// <param name="content">The displayed label.</param>
    /// <returns>The button definition.</returns>
    private static FrameworkElementFactory CreateNavigationButton(string name, string content)
    {
        var button = new FrameworkElementFactory(typeof(Button), name);
        button.SetValue(ContentControl.ContentProperty, content);
        button.SetValue(MinHeightProperty, DayMinWidth);
        button.SetValue(MinWidthProperty, DayMinWidth);
        button.SetValue(MarginProperty, new Thickness(1));
        return button;
    }

    /// <summary>Hooks a new set of application-supplied or default template parts.</summary>
    private void AttachPresentation()
    {
        _monthView = GetTemplateChild("PART_MonthView") as Grid;
        _yearView = GetTemplateChild("PART_YearView") as Grid;
        _headerButton = GetTemplateChild("PART_HeaderButton") as Button;
        _previousButton = GetTemplateChild("PART_PreviousButton") as Button;
        _nextButton = GetTemplateChild("PART_NextButton") as Button;
        if (_headerButton is not null)
        {
            _headerButton.Click += OnHeaderClick;
        }

        if (_previousButton is not null)
        {
            _previousButton.Click += OnPreviousClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click += OnNextClick;
        }

        PopulateMonth();
        PopulateYear();
    }

    /// <summary>Disconnects retired parts so retained visuals cannot navigate the new template.</summary>
    private void DetachPresentation()
    {
        if (_headerButton is not null)
        {
            _headerButton.Click -= OnHeaderClick;
        }

        if (_previousButton is not null)
        {
            _previousButton.Click -= OnPreviousClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextClick;
        }

        if (_monthView is not null)
        {
            foreach (var child in _monthView.Children)
            {
                if (child is CalendarDayButton button)
                {
                    button.Click -= OnDayClick;
                    button.Initialized -= OnDayInitialized;
                    button.RemoveHandler(PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnDayPreviewMouseLeftButtonDown));
                    button.RemoveHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(OnDayMouseLeftButtonUp));
                    button.RemoveHandler(PreviewKeyDownEvent, new KeyEventHandler(OnCellPreviewKeyDown));
                }
            }
        }

        if (_yearView is null)
        {
            return;
        }

        foreach (var child in _yearView.Children)
        {
            if (child is CalendarButton button)
            {
                button.Click -= OnPeriodClick;
                button.RemoveHandler(PreviewKeyDownEvent, new KeyEventHandler(OnCellPreviewKeyDown));
            }
        }
    }

    /// <summary>Allocates seven weekday titles followed by forty-two stable day buttons.</summary>
    private void PopulateMonth()
    {
        if (_monthView is null)
        {
            return;
        }

        _monthView.Children.Clear();
        EnsureGrid(_monthView, DaysPerWeek, DaysPerWeek);
        for (var column = 0; column < DaysPerWeek; column++)
        {
            var title = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, Margin = new(TitleMargin) };
            Grid.SetColumn(title, column);
            _ = _monthView.Children.Add(title);
        }

        for (var index = 0; index < DayCount; index++)
        {
            var button = new CalendarDayButton { MinWidth = DayMinWidth, MinHeight = DayMinHeight, Margin = new(1) };
            Grid.SetColumn(button, index % DaysPerWeek);
            Grid.SetRow(button, (index / DaysPerWeek) + 1);
            button.Click += OnDayClick;
            button.Initialized += OnDayInitialized;
            button.AddHandler(PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnDayPreviewMouseLeftButtonDown), true);
            button.AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(OnDayMouseLeftButtonUp), true);
            button.AddHandler(PreviewKeyDownEvent, new KeyEventHandler(OnCellPreviewKeyDown), true);
            _ = _monthView.Children.Add(button);
        }
    }

    /// <summary>Allocates twelve stable month or year buttons.</summary>
    private void PopulateYear()
    {
        if (_yearView is null)
        {
            return;
        }

        _yearView.Children.Clear();
        EnsureGrid(_yearView, YearRows, YearColumns);
        for (var index = 0; index < MonthsPerYear; index++)
        {
            var button = new CalendarButton { MinWidth = PeriodMinWidth, MinHeight = PeriodMinHeight, Margin = new(1) };
            Grid.SetColumn(button, index % YearColumns);
            Grid.SetRow(button, index / YearColumns);
            button.Click += OnPeriodClick;
            button.AddHandler(PreviewKeyDownEvent, new KeyEventHandler(OnCellPreviewKeyDown), true);
            _ = _yearView.Children.Add(button);
        }
    }

    /// <summary>Updates all day labels and states without rebuilding the visual tree.</summary>
    /// <param name="date">The displayed day.</param>
    /// <param name="owner">The owning calendar.</param>
    private void UpdateMonth(DateOnly date, Calendar owner)
    {
        if (_monthView is null)
        {
            return;
        }

        var format = CalendarDateCulture.GetDateFormat(owner);
        for (var column = 0; column < DaysPerWeek; column++)
        {
            if (_monthView.Children[column] is TextBlock title)
            {
                title.Text = format.ShortestDayNames[((int)owner.FirstDayOfWeek + column) % DaysPerWeek];
            }
        }

        var first = new DateOnly(date.Year, date.Month, 1);
        var preceding = ((int)first.DayOfWeek - (int)owner.FirstDayOfWeek + DaysPerWeek) % DaysPerWeek;
        preceding = preceding == 0 ? DaysPerWeek : preceding;
        for (var index = 0; index < DayCount; index++)
        {
            var button = (CalendarDayButton)_monthView.Children[index + DaysPerWeek];
            var dayNumber = first.DayNumber - preceding + index;
            button.Style = owner.CalendarDayButtonStyle;
            if (dayNumber < DateOnly.MinValue.DayNumber || dayNumber > DateOnly.MaxValue.DayNumber)
            {
                button.DataContext = null;
                button.Content = null;
                button.Visibility = Visibility.Hidden;
                button.IsEnabled = false;
                button.SetDayState(false, false, true, false, false);
                continue;
            }

            var day = DateOnly.FromDayNumber(dayNumber);
            var value = day.ToDateTime(TimeOnly.MinValue);
            var blackedOut = owner.BlackoutDates.Contains(value);
            var selected = owner.SelectedDates.Contains(value);
            var inactive = day.Month != date.Month;
            var today = day == DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().Date);
            var inRange = IsInRange(day, owner);
            button.DataContext = value;
            button.Content = day.Day.ToString(CalendarDateCulture.GetCulture(owner));
            button.Visibility = inRange ? Visibility.Visible : Visibility.Hidden;
            button.IsEnabled = inRange;
            button.SetDayState(blackedOut, false, inactive, selected, today);
            UpdateDayAppearance(button, owner.IsTodayHighlighted);
        }
    }

    /// <summary>Updates month or decade tiles and their selection states.</summary>
    /// <param name="date">The displayed day.</param>
    /// <param name="owner">The owning calendar.</param>
    private void UpdateYear(DateOnly date, Calendar owner)
    {
        if (_yearView is null)
        {
            return;
        }

        var decade = date.Year - (date.Year % YearsPerDecade);
        for (var index = 0; index < MonthsPerYear; index++)
        {
            var button = (CalendarButton)_yearView.Children[index];
            var year = owner.DisplayMode == CalendarMode.Decade ? decade - 1 + index : date.Year;
            UpdatePeriod(button, owner, year, index);
        }
    }

    /// <summary>Updates the header and page availability.</summary>
    /// <param name="date">The displayed day.</param>
    /// <param name="owner">The owning calendar.</param>
    private void UpdateNavigation(DateOnly date, Calendar owner)
    {
        if (_headerButton is not null)
        {
            _headerButton.Content = owner.DisplayMode switch
            {
                CalendarMode.Month => owner.DisplayDate.ToString("Y", CalendarDateCulture.GetDateFormat(owner)),
                CalendarMode.Year => date.Year.ToString(CalendarDateCulture.GetCulture(owner)),
                _ => string.Create(CalendarDateCulture.GetCulture(owner), $"{date.Year - (date.Year % YearsPerDecade)}-{date.Year - (date.Year % YearsPerDecade) + LastYearOffset}")
            };
            _headerButton.IsEnabled = owner.DisplayMode != CalendarMode.Decade;
        }

        if (_previousButton is not null)
        {
            _previousButton.IsEnabled = CanNavigate(date, owner, -1);
        }

        if (_nextButton is null)
        {
            return;
        }

        _nextButton.IsEnabled = CanNavigate(date, owner, 1);
    }

    /// <summary>Moves the header from month to year or year to decade.</summary>
    /// <param name="sender">The header.</param>
    /// <param name="e">The click event.</param>
    private void OnHeaderClick(object? sender, RoutedEventArgs e)
    {
        if (Owner is not { } owner || owner.DisplayMode == CalendarMode.Decade)
        {
            return;
        }

        owner.SetCurrentValue(Calendar.DisplayModeProperty, owner.DisplayMode == CalendarMode.Month ? CalendarMode.Year : CalendarMode.Decade);
    }

    /// <summary>Moves to the preceding visible page.</summary>
    /// <param name="sender">The previous button.</param>
    /// <param name="e">The click event.</param>
    private void OnPreviousClick(object? sender, RoutedEventArgs e) => Navigate(-1);

    /// <summary>Moves to the following visible page.</summary>
    /// <param name="sender">The next button.</param>
    /// <param name="e">The click event.</param>
    private void OnNextClick(object? sender, RoutedEventArgs e) => Navigate(1);

    /// <summary>Moves the display without changing its selection.</summary>
    /// <param name="direction">The page direction.</param>
    private void Navigate(int direction)
    {
        if (Owner is not { } owner)
        {
            return;
        }

        var date = DateOnly.FromDateTime(owner.DisplayDate);
        if (!CanNavigate(date, owner, direction))
        {
            return;
        }

        var months = owner.DisplayMode switch { CalendarMode.Month => 1, CalendarMode.Year => MonthsPerYear, _ => MonthsPerDecade };
        var position = ((date.Year - 1) * MonthsPerYear) + date.Month - 1 + (months * direction);
        position = Math.Clamp(position, 0, (MaximumYear * MonthsPerYear) - 1);
        var next = new DateOnly((position / MonthsPerYear) + 1, (position % MonthsPerYear) + 1, 1);
        owner.SetCurrentValue(Calendar.DisplayDateProperty, next.ToDateTime(TimeOnly.MinValue));
    }

    /// <summary>Selects an available day and navigates inactive days into view.</summary>
    /// <param name="sender">The day button.</param>
    /// <param name="e">The click event.</param>
    private void OnDayClick(object? sender, RoutedEventArgs e)
    {
        if (Owner is not { } owner || sender is not CalendarDayButton { DataContext: DateTime value, IsEnabled: true } button || button.IsBlackedOut)
        {
            return;
        }

        var day = DateOnly.FromDateTime(value);
        if (owner.SelectionMode != CalendarSelectionMode.None)
        {
            SelectDay(day, owner);
        }

        if (!button.IsInactive)
        {
            return;
        }

        owner.SetCurrentValue(Calendar.DisplayDateProperty, value);
    }

    /// <summary>Restores date-state theme values after each generated button initializes its inherited button theme.</summary>
    /// <param name="sender">The initialized day.</param>
    /// <param name="e">The initialization event.</param>
    private void OnDayInitialized(object? sender, EventArgs e)
    {
        if (sender is not CalendarDayButton button || Owner is not { } owner)
        {
            return;
        }

        UpdateDayAppearance(button, owner.IsTodayHighlighted);
    }

    /// <summary>Selects on pointer press before the release notification can close a hosting date picker.</summary>
    /// <param name="sender">The generated day button.</param>
    /// <param name="e">The original preview mouse event.</param>
    private void OnDayPreviewMouseLeftButtonDown(object? sender, MouseButtonEventArgs e)
    {
        OnDayClick(sender, e);
        e.Handled = true;
    }

    /// <summary>Reports an allowed mouse activation separately from keyboard and programmatic clicks.</summary>
    /// <param name="sender">The generated day button.</param>
    /// <param name="e">The original mouse event.</param>
    private void OnDayMouseLeftButtonUp(object? sender, MouseButtonEventArgs e)
    {
        if (sender is not CalendarDayButton { DataContext: DateTime, IsEnabled: true, IsBlackedOut: false })
        {
            return;
        }

        Owner?.NotifyDayButtonActivated();
    }

    /// <summary>Forwards a generated cell's original key event to the calendar host.</summary>
    /// <param name="sender">The generated day or period button.</param>
    /// <param name="e">The original preview key event.</param>
    private void OnCellPreviewKeyDown(object? sender, KeyEventArgs e) => Owner?.NotifyDayOrMonthPreviewKeyDown(e);

    /// <summary>Applies ordinary, control-click or shift-click selection.</summary>
    /// <param name="day">The clicked day.</param>
    /// <param name="owner">The owning calendar.</param>
    private void SelectDay(DateOnly day, Calendar owner)
    {
        var value = day.ToDateTime(TimeOnly.MinValue);
        var rangeMode = owner.SelectionMode is CalendarSelectionMode.SingleRange or CalendarSelectionMode.MultipleRange;
        if (rangeMode && (Keyboard.Modifiers & ModifierKeys.Shift) != 0 && _selectionAnchor is { } anchor)
        {
            if (owner.SelectionMode == CalendarSelectionMode.MultipleRange && (Keyboard.Modifiers & ModifierKeys.Control) == 0)
            {
                owner.SelectedDates.Clear();
            }

            owner.SelectedDates.AddRange(anchor.ToDateTime(TimeOnly.MinValue), value);
        }
        else if (owner.SelectionMode is CalendarSelectionMode.SingleDate or CalendarSelectionMode.MultipleRange && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            ToggleDay(day, owner);
            _selectionAnchor = day;
        }
        else
        {
            owner.SelectedDates.Replace(value);
            _selectionAnchor = day;
        }
    }

    /// <summary>Drills from a month or year tile into the next finer display.</summary>
    /// <param name="sender">The period button.</param>
    /// <param name="e">The click event.</param>
    private void OnPeriodClick(object? sender, RoutedEventArgs e)
    {
        if (Owner is not { } owner || sender is not CalendarButton { DataContext: DateTime date, IsEnabled: true })
        {
            return;
        }

        var current = owner.DisplayDate;
        var month = owner.DisplayMode == CalendarMode.Decade ? current.Month : date.Month;
        var day = new DateOnly(date.Year, month, Math.Min(current.Day, DateTime.DaysInMonth(date.Year, month)));
        owner.SetCurrentValue(Calendar.DisplayDateProperty, day.ToDateTime(TimeOnly.FromDateTime(current), current.Kind));
        owner.SetCurrentValue(Calendar.DisplayModeProperty, owner.DisplayMode == CalendarMode.Decade ? CalendarMode.Year : CalendarMode.Month);
    }
}
