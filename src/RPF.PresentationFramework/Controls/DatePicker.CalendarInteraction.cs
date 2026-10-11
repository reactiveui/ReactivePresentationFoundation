// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Connects picker presentation properties to its composed calendar.</summary>
public partial class DatePicker
{
    /// <summary>Creates live dependency-property bindings that application calendar values can replace.</summary>
    private void InitializeCalendarPresentation()
    {
        _calendar.HorizontalAlignment = HorizontalAlignment.Left;
        _calendar.VerticalAlignment = VerticalAlignment.Top;
        BindCalendarProperty(ForegroundProperty, ForegroundProperty);
        BindCalendarProperty(StyleProperty, CalendarStyleProperty);
        BindCalendarProperty(Calendar.IsTodayHighlightedProperty, IsTodayHighlightedProperty);
        BindCalendarProperty(Calendar.FirstDayOfWeekProperty, FirstDayOfWeekProperty);
        BindCalendarProperty(FlowDirectionProperty, FlowDirectionProperty);
        _calendar.DayButtonActivated += OnCalendarDayButtonActivated;
        _calendar.DayOrMonthPreviewKeyDown += OnCalendarDayOrMonthPreviewKeyDown;
    }

    /// <summary>Binds a calendar dependency property directly to the picker dependency property.</summary>
    /// <param name="target">The calendar property receiving the live value.</param>
    /// <param name="source">The picker property providing its value.</param>
    private void BindCalendarProperty(DependencyProperty target, DependencyProperty source) =>
        _ = BindingOperations.SetBinding(_calendar, target, new Binding { Source = this, Path = new(source) });

    /// <summary>Commits an allowed day-button mouse release without reacting to programmatic selection.</summary>
    /// <param name="sender">The owned calendar.</param>
    /// <param name="e">The day activation notification.</param>
    private void OnCalendarDayButtonActivated(object? sender, EventArgs e) => SetCurrentValue(IsDropDownOpenProperty, false);

    /// <summary>Accepts month selections or cancels keyboard edits back to the opening selection.</summary>
    /// <param name="sender">The owned calendar.</param>
    /// <param name="e">The preview input from a generated day or period button.</param>
    private void OnCalendarDayOrMonthPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape && (e.Key is not (Key.Enter or Key.Space) || _calendar.DisplayMode != CalendarMode.Month))
        {
            return;
        }

        SetCurrentValue(IsDropDownOpenProperty, false);
        if (e.Key != Key.Escape)
        {
            return;
        }

        SetCurrentValue(SelectedDateProperty, _originalSelectedDate);
    }
}
