// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Controls;

/// <summary>Provides date selection and display state.</summary>
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical selection collection.")]
public partial class Calendar : Control
{
    /// <summary>Identifies the DisplayDate dependency property.</summary>
    public static readonly DependencyProperty DisplayDateProperty = DependencyProperty.Register(
        nameof(DisplayDate),
            typeof(DateTime),
            typeof(Calendar),
            new(
                DateTime.Today,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(DisplayDate), value)));

    /// <summary>Identifies the DisplayDateStart dependency property.</summary>
    public static readonly DependencyProperty DisplayDateStartProperty = DependencyProperty.Register(
        nameof(DisplayDateStart),
            typeof(DateTime?),
            typeof(Calendar),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(DisplayDateStart), value)));

    /// <summary>Identifies the DisplayDateEnd dependency property.</summary>
    public static readonly DependencyProperty DisplayDateEndProperty = DependencyProperty.Register(
        nameof(DisplayDateEnd),
            typeof(DateTime?),
            typeof(Calendar),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(DisplayDateEnd), value)));

    /// <summary>Identifies the FirstDayOfWeek dependency property.</summary>
    public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
        nameof(FirstDayOfWeek),
            typeof(DayOfWeek),
            typeof(Calendar),
            new(
                CalendarDateCulture.GetDateFormat(CultureInfo.CurrentCulture).FirstDayOfWeek,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(FirstDayOfWeek), value)),
            static value => value is DayOfWeek day && day >= DayOfWeek.Sunday && day <= DayOfWeek.Saturday);

    /// <summary>Identifies the IsTodayHighlighted dependency property.</summary>
    public static readonly DependencyProperty IsTodayHighlightedProperty = DependencyProperty.Register(
        nameof(IsTodayHighlighted),
            typeof(bool),
            typeof(Calendar),
            new(
                true,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(IsTodayHighlighted), value)));

    /// <summary>Identifies the SelectedDate dependency property.</summary>
    public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
        nameof(SelectedDate),
            typeof(DateTime?),
            typeof(Calendar),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(SelectedDate), value)));

    /// <summary>Identifies the CalendarButtonStyle dependency property.</summary>
    public static readonly DependencyProperty CalendarButtonStyleProperty = DependencyProperty.Register(
        nameof(CalendarButtonStyle),
            typeof(Style),
            typeof(Calendar),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(CalendarButtonStyle), value)));

    /// <summary>Identifies the CalendarDayButtonStyle dependency property.</summary>
    public static readonly DependencyProperty CalendarDayButtonStyleProperty = DependencyProperty.Register(
        nameof(CalendarDayButtonStyle),
            typeof(Style),
            typeof(Calendar),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(CalendarDayButtonStyle), value)));

    /// <summary>Identifies the CalendarItemStyle dependency property.</summary>
    public static readonly DependencyProperty CalendarItemStyleProperty = DependencyProperty.Register(
        nameof(CalendarItemStyle),
            typeof(Style),
            typeof(Calendar),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(CalendarItemStyle), value)));

    /// <summary>Identifies the DisplayMode dependency property.</summary>
    public static readonly DependencyProperty DisplayModeProperty = DependencyProperty.Register(
        nameof(DisplayMode),
            typeof(CalendarMode),
            typeof(Calendar),
            new(
                CalendarMode.Month,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(DisplayMode), value)),
            static value => value is CalendarMode mode && mode >= CalendarMode.Month && mode <= CalendarMode.Decade);

    /// <summary>Identifies the SelectionMode dependency property.</summary>
    public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(
        nameof(SelectionMode),
            typeof(CalendarSelectionMode),
            typeof(Calendar),
            new(
                CalendarSelectionMode.SingleDate,
            OnDatePropertyChanged,
            static (owner, value) => ((Calendar)owner).CoerceDateProperty(nameof(SelectionMode), value)),
            static value => value is CalendarSelectionMode mode && mode >= CalendarSelectionMode.SingleDate && mode <= CalendarSelectionMode.None);

    /// <summary>Gets or sets the DisplayDate value.</summary>
    public DateTime DisplayDate { get => (DateTime)GetValue(DisplayDateProperty)!; set => SetValue(DisplayDateProperty, value); }

    /// <summary>Gets or sets the DisplayDateStart value.</summary>
    public DateTime? DisplayDateStart { get => (DateTime?)GetValue(DisplayDateStartProperty)!; set => SetValue(DisplayDateStartProperty, value); }

    /// <summary>Gets or sets the DisplayDateEnd value.</summary>
    public DateTime? DisplayDateEnd { get => (DateTime?)GetValue(DisplayDateEndProperty)!; set => SetValue(DisplayDateEndProperty, value); }

    /// <summary>Gets or sets the FirstDayOfWeek value.</summary>
    public DayOfWeek FirstDayOfWeek { get => (DayOfWeek)GetValue(FirstDayOfWeekProperty)!; set => SetValue(FirstDayOfWeekProperty, value); }

    /// <summary>Gets or sets the IsTodayHighlighted value.</summary>
    public bool IsTodayHighlighted { get => (bool)GetValue(IsTodayHighlightedProperty)!; set => SetValue(IsTodayHighlightedProperty, value); }

    /// <summary>Gets or sets the SelectedDate value.</summary>
    public DateTime? SelectedDate { get => (DateTime?)GetValue(SelectedDateProperty)!; set => SetValue(SelectedDateProperty, value); }

    /// <summary>Gets or sets the CalendarButtonStyle value.</summary>
    public Style? CalendarButtonStyle { get => (Style?)GetValue(CalendarButtonStyleProperty)!; set => SetValue(CalendarButtonStyleProperty, value); }

    /// <summary>Gets or sets the CalendarDayButtonStyle value.</summary>
    public Style? CalendarDayButtonStyle { get => (Style?)GetValue(CalendarDayButtonStyleProperty)!; set => SetValue(CalendarDayButtonStyleProperty, value); }

    /// <summary>Gets or sets the CalendarItemStyle value.</summary>
    public Style? CalendarItemStyle { get => (Style?)GetValue(CalendarItemStyleProperty)!; set => SetValue(CalendarItemStyleProperty, value); }

    /// <summary>Gets or sets the DisplayMode value.</summary>
    public CalendarMode DisplayMode { get => (CalendarMode)GetValue(DisplayModeProperty)!; set => SetValue(DisplayModeProperty, value); }

    /// <summary>Gets or sets the SelectionMode value.</summary>
    public CalendarSelectionMode SelectionMode { get => (CalendarSelectionMode)GetValue(SelectionModeProperty)!; set => SetValue(SelectionModeProperty, value); }
}
