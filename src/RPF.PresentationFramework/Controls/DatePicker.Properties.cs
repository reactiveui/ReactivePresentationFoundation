// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Controls;

/// <summary>Provides date selection and display state.</summary>
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical selection collection.")]
public partial class DatePicker : Control
{
    /// <summary>Identifies the DisplayDate dependency property.</summary>
    public static readonly DependencyProperty DisplayDateProperty = DependencyProperty.Register(
        nameof(DisplayDate),
            typeof(DateTime),
            typeof(DatePicker),
            new(
                DateTime.Today,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(DisplayDate), value)));

    /// <summary>Identifies the DisplayDateStart dependency property.</summary>
    public static readonly DependencyProperty DisplayDateStartProperty = DependencyProperty.Register(
        nameof(DisplayDateStart),
            typeof(DateTime?),
            typeof(DatePicker),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(DisplayDateStart), value)));

    /// <summary>Identifies the DisplayDateEnd dependency property.</summary>
    public static readonly DependencyProperty DisplayDateEndProperty = DependencyProperty.Register(
        nameof(DisplayDateEnd),
            typeof(DateTime?),
            typeof(DatePicker),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(DisplayDateEnd), value)));

    /// <summary>Identifies the FirstDayOfWeek dependency property.</summary>
    public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
        nameof(FirstDayOfWeek),
            typeof(DayOfWeek),
            typeof(DatePicker),
            new(
                CalendarDateCulture.GetDateFormat(CultureInfo.CurrentCulture).FirstDayOfWeek,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(FirstDayOfWeek), value)),
            static value => value is DayOfWeek day && day >= DayOfWeek.Sunday && day <= DayOfWeek.Saturday);

    /// <summary>Identifies the IsTodayHighlighted dependency property.</summary>
    public static readonly DependencyProperty IsTodayHighlightedProperty = DependencyProperty.Register(
        nameof(IsTodayHighlighted),
            typeof(bool),
            typeof(DatePicker),
            new(
                false,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(IsTodayHighlighted), value)));

    /// <summary>Identifies the SelectedDate dependency property.</summary>
    public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
        nameof(SelectedDate),
            typeof(DateTime?),
            typeof(DatePicker),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(SelectedDate), value)));

    /// <summary>Identifies the CalendarStyle dependency property.</summary>
    public static readonly DependencyProperty CalendarStyleProperty = DependencyProperty.Register(
        nameof(CalendarStyle),
            typeof(Style),
            typeof(DatePicker),
            new(
                null,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(CalendarStyle), value)));

    /// <summary>Identifies the IsDropDownOpen dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
            typeof(bool),
            typeof(DatePicker),
            new(
                false,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(IsDropDownOpen), value)));

    /// <summary>Identifies the SelectedDateFormat dependency property.</summary>
    public static readonly DependencyProperty SelectedDateFormatProperty = DependencyProperty.Register(
        nameof(SelectedDateFormat),
            typeof(DatePickerFormat),
            typeof(DatePicker),
            new(
                DatePickerFormat.Long,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(SelectedDateFormat), value)),
            static value => value is DatePickerFormat format && (format is DatePickerFormat.Long or DatePickerFormat.Short));

    /// <summary>Identifies the Text dependency property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
            typeof(string),
            typeof(DatePicker),
            new(
                string.Empty,
            OnDatePropertyChanged,
            static (owner, value) => ((DatePicker)owner).CoerceDateProperty(nameof(Text), value)));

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

    /// <summary>Gets or sets the CalendarStyle value.</summary>
    public Style? CalendarStyle { get => (Style?)GetValue(CalendarStyleProperty)!; set => SetValue(CalendarStyleProperty, value); }

    /// <summary>Gets or sets the IsDropDownOpen value.</summary>
    public bool IsDropDownOpen { get => (bool)GetValue(IsDropDownOpenProperty)!; set => SetValue(IsDropDownOpenProperty, value); }

    /// <summary>Gets or sets the SelectedDateFormat value.</summary>
    public DatePickerFormat SelectedDateFormat { get => (DatePickerFormat)GetValue(SelectedDateFormatProperty)!; set => SetValue(SelectedDateFormatProperty, value); }

    /// <summary>Gets or sets the Text value.</summary>
    public string Text { get => (string)GetValue(TextProperty)!; set => SetValue(TextProperty, value); }
}
