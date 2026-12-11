// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;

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

    /// <summary>The text that accessibility clients read for the previous button when its template gives it no content.</summary>
    private const string PreviousButtonName = "Previous button";

    /// <summary>The text that accessibility clients read for the next button when its template gives it no content.</summary>
    private const string NextButtonName = "Next button";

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

    /// <summary>The data template of the titles of the days of the week, which the template of the item holds in its resources.</summary>
    private DataTemplate? _dayTitleTemplate;

    /// <summary>The day that begins an extended selection.</summary>
    private DateOnly? _selectionAnchor;

    /// <summary>Initializes static members of the <see cref="CalendarItem"/> class: the type is the default style key, as in WPF.</summary>
    static CalendarItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarItem), new FrameworkPropertyMetadata(typeof(CalendarItem)));
        FocusableProperty.OverrideMetadata(typeof(CalendarItem), new FrameworkPropertyMetadata(false));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(CalendarItem), new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(CalendarItem), new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));
        IsEnabledProperty.OverrideMetadata(typeof(CalendarItem), new UIPropertyMetadata(OnVisualStatePropertyChanged));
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
        if (owner.DisplayMode == CalendarMode.Month)
        {
            if (_monthView is not null)
            {
                UpdateMonth(date, owner);
            }

            return;
        }

        if (_yearView is null)
        {
            return;
        }

        UpdateYear(date, owner);
    }

    /// <summary>Finds the parts of the template and hooks their events, as <c>CalendarItem.OnApplyTemplate</c> of WPF does.</summary>
    private void AttachPresentation()
    {
        _monthView = GetTemplateChild("PART_MonthView") as Grid;
        _yearView = GetTemplateChild("PART_YearView") as Grid;
        _headerButton = GetTemplateChild("PART_HeaderButton") as Button;
        _previousButton = GetTemplateChild("PART_PreviousButton") as Button;
        _nextButton = GetTemplateChild("PART_NextButton") as Button;

        // Unlike Silverlight, WPF does not find the elements in the resources of a template with GetTemplateChild.
        _dayTitleTemplate = Template is { } template && template.Resources.Contains(DayTitleTemplateResourceKey) ? template.Resources[DayTitleTemplateResourceKey] as DataTemplate : null;
        if (_headerButton is not null)
        {
            _headerButton.Click += OnHeaderClick;
        }

        if (_previousButton is not null)
        {
            // The text is no part of the look of the template, which has no content for it; accessibility clients read it.
            _previousButton.Content ??= PreviousButtonName;
            _previousButton.Click += OnPreviousClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Content ??= NextButtonName;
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

    /// <summary>Adds the seven titles of the days of the week, which the day title template presents, and forty-two day buttons to the month view.</summary>
    private void PopulateMonth()
    {
        if (_monthView is null)
        {
            return;
        }

        _monthView.Children.Clear();
        for (var column = 0; column < DaysPerWeek; column++)
        {
            var title = _dayTitleTemplate?.LoadContent() as FrameworkElement ?? new ContentControl();
            Grid.SetRow(title, 0);
            Grid.SetColumn(title, column);
            _ = _monthView.Children.Add(title);
        }

        for (var index = 0; index < DayCount; index++)
        {
            var button = new CalendarDayButton { Owner = Owner };
            _ = BindingOperations.SetBinding(button, StyleProperty, new Binding { Path = new(Calendar.CalendarDayButtonStyleProperty), Source = Owner });
            Grid.SetColumn(button, index % DaysPerWeek);
            Grid.SetRow(button, (index / DaysPerWeek) + 1);
            button.Click += OnDayClick;
            button.AddHandler(PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnDayPreviewMouseLeftButtonDown), true);
            button.AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler(OnDayMouseLeftButtonUp), true);
            button.AddHandler(PreviewKeyDownEvent, new KeyEventHandler(OnCellPreviewKeyDown), true);
            _ = _monthView.Children.Add(button);
        }
    }

    /// <summary>Adds twelve month or year buttons to the year view.</summary>
    private void PopulateYear()
    {
        if (_yearView is null)
        {
            return;
        }

        _yearView.Children.Clear();
        for (var index = 0; index < MonthsPerYear; index++)
        {
            var button = new CalendarButton { Owner = Owner };
            _ = BindingOperations.SetBinding(button, StyleProperty, new Binding { Path = new(Calendar.CalendarButtonStyleProperty), Source = Owner });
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

        var format = CalendarDateCulture.GetDateFormat(this);
        for (var column = 0; column < DaysPerWeek; column++)
        {
            if (_monthView.Children[column] is FrameworkElement title)
            {
                title.DataContext = format.ShortestDayNames[((int)owner.FirstDayOfWeek + column) % DaysPerWeek];
            }
        }

        var first = new DateOnly(date.Year, date.Month, 1);
        var preceding = ((int)first.DayOfWeek - (int)owner.FirstDayOfWeek + DaysPerWeek) % DaysPerWeek;
        preceding = preceding == 0 ? DaysPerWeek : preceding;
        for (var index = 0; index < DayCount; index++)
        {
            var button = (CalendarDayButton)_monthView.Children[index + DaysPerWeek];
            var dayNumber = first.DayNumber - preceding + index;
            button.Owner = owner;
            if (dayNumber < DateOnly.MinValue.DayNumber || dayNumber > DateOnly.MaxValue.DayNumber)
            {
                button.Visibility = Visibility.Hidden;
                button.IsEnabled = false;
                button.SetDayState(false, false, true, false, false);
                button.DataContext = null;
                button.SetCurrentValue(ContentControl.ContentProperty, string.Empty);
                continue;
            }

            var day = DateOnly.FromDayNumber(dayNumber);
            var value = day.ToDateTime(TimeOnly.MinValue);
            var blackedOut = owner.BlackoutDates.Contains(value);
            var selected = owner.SelectedDates.Contains(value);
            var inactive = day.Month != date.Month;
            var today = day == DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().Date);
            var inRange = IsInRange(day, owner);
            button.Visibility = Visibility.Visible;
            if (inRange)
            {
                button.IsEnabled = true;
                button.SetDayState(blackedOut, false, inactive, selected, today);
            }
            else
            {
                button.IsEnabled = false;
                button.Visibility = Visibility.Hidden;
            }

            button.DataContext = value;
            button.SetCurrentValue(ContentControl.ContentProperty, day.Day.ToString(CalendarDateCulture.GetCulture(this)));
            button.NotifyNeedsVisualStateUpdate();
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
            var decadeStart = date.Year - (date.Year % YearsPerDecade);
            var decadeEnd = decadeStart + LastYearOffset;
            _headerButton.Content = owner.DisplayMode switch
            {
                CalendarMode.Month => owner.DisplayDate.ToString("Y", CalendarDateCulture.GetDateFormat(this)),
                CalendarMode.Year => date.Year.ToString(CalendarDateCulture.GetCulture(this)),
                _ => FlowDirection == FlowDirection.RightToLeft
                    ? string.Create(CalendarDateCulture.GetCulture(this), $"{decadeEnd}-{decadeStart}")
                    : string.Create(CalendarDateCulture.GetCulture(this), $"{decadeStart}-{decadeEnd}")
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
