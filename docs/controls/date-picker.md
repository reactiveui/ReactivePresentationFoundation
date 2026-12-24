# DatePicker

[Docs](../README.md) > [Controls](README.md) > DatePicker

**In one line:** a `DatePicker` is a text box with a drop-down calendar for entering one date.

The user can type a date or pick one. It is the current built-in WPF control for entering a date. It does not enter a time.

> [!IMPORTANT]
> **Limit: create the date picker in C#.** The portable XAML compiler does not accept `DatePicker` yet.

## Show a date picker

Declare a panel in XAML, then create the date picker in C#.

```xml
<StackPanel x:Name="Host">
    <TextBlock x:Name="StatusText" />
</StackPanel>
```

```csharp
var birthday = new DatePicker();
birthday.SelectedDateChanged += (_, _) =>
{
    if (birthday.SelectedDate is { } date)
    {
        StatusText.Text = date.ToLongDateString();
    }
};
Host.Children.Add(birthday);
```

`SelectedDate` is a `DateTime?`. It is `null` when there is no date.

![A date picker with a text box showing Friday, December 18, 2026, a calendar button to its right, and a drop-down calendar below with the 18th marked.](../images/controls/date-picker-parts.jpg)

## Set or bind the date

```csharp
using System.Windows.Data;

birthday.SetBinding(DatePicker.SelectedDateProperty, new Binding("DueDate") { Mode = BindingMode.TwoWay });
birthday.SelectedDateFormat = DatePickerFormat.Long;
```

`SelectedDateFormat` is `Short` or `Long`. The format follows the language of the control. See [data binding](../data/data-binding.md).

## Keep the choice in range

```csharp
birthday.DisplayDateStart = new DateTime(1900, 1, 1);
birthday.DisplayDateEnd = DateTime.Today;
birthday.BlackoutDates.Add(new CalendarDateRange(new DateTime(2000, 1, 1)));
```

The user cannot pick a date in `BlackoutDates`.

## Handle text that is not a date

The picker raises `DateValidationError` when it cannot read the typed text.

```csharp
birthday.DateValidationError += (_, e) => StatusText.Text = $"'{e.Text}' is not a date";
```

Set `e.ThrowException` to `true` to raise the error as an exception instead.

> [!WARNING]
> **Watch out: the picker reads the text after every change.** A half-typed date is rejected or completed at once, so typing key by key does not work well. Let users pick from the calendar.

## Members you use most

| Member | What it does |
| --- | --- |
| `SelectedDate` | The chosen date, or `null`. |
| `Text` | The text in the box. |
| `IsDropDownOpen` | Opens or closes the calendar. |
| `DisplayDate` | The month shown when the calendar opens. |
| `BlackoutDates` | Days the user cannot pick. |
| `FirstDayOfWeek` | The first column of the calendar. |
| `CalendarStyle` | Restyles the calendar. |
| `CalendarOpened`, `CalendarClosed` | Raised when the drop-down opens and closes. |

## Observe the date reactively

This example shows the picked date in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable date = birthday.ObserveSelectedDate()
    .Subscribe(value => Title = value?.ToShortDateString() ?? "Pick a date");
Closed += (_, _) => date.Dispose();
```

`ObserveText()`, `ObserveIsDropDownOpen()`, `ObserveCalendarOpened()` and `ObserveDateValidationError()` also exist.

## Go deeper

[`DatePicker`](../reference/system-windows-controls.md) derives from `Control`.

### How it works

The picker creates one [`Calendar`](calendar.md) and places it in the template's popup. It binds the calendar's `FirstDayOfWeek`, `IsTodayHighlighted`, `Style`, `Foreground` and `FlowDirection` to its own properties.

| Template part | Type | Job |
| --- | --- | --- |
| `PART_TextBox` | `DatePickerTextBox` | Shows and edits `Text`. |
| `PART_Button` | `Button` | Opens and closes the calendar. |
| `PART_Popup` | `Popup` | Holds the calendar. |

`DatePickerTextBox` has its own `PART_Watermark` part. It shows "Select a date" while the box is empty.

| State group | States |
| --- | --- |
| `DatePicker` | `Normal`, `Disabled` |
| `DatePickerTextBox` watermark | `Watermarked`, `Unwatermarked` |
| `DatePickerTextBox` focus | `Focused`, `Unfocused` |

Each change of `Text` is parsed with the Gregorian date format of the control. The control uses the `Language` culture if you set `Language`, and the current culture otherwise. The time of day is dropped.

### Events in order

A change of `SelectedDate` updates `Text`, moves `DisplayDate` to that month and then raises `SelectedDateChanged`. The event is a direct routed event, so it does not bubble.

Text that cannot be used raises `DateValidationError`. Then the text returns to the selected date. `e.Exception` is a `FormatException` or an `ArgumentOutOfRangeException`.

Opening the popup resets the calendar to month view and raises `CalendarOpened`. Closing raises `CalendarClosed`.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `SelectedDate` | `DateTime?` | `null` | The chosen date. |
| `Text` | `string` | Empty | The text in the box. |
| `DisplayDate` | `DateTime` | Today | The month on show. It stays inside the range. |
| `DisplayDateStart`, `DisplayDateEnd` | `DateTime?` | `null` | The range of dates. An end before the start becomes the start. |
| `SelectedDateFormat` | `DatePickerFormat` | `Long` | Long or short date text. |
| `FirstDayOfWeek` | `DayOfWeek` | From the culture | Follows `Language` until you set it. |
| `IsTodayHighlighted` | `bool` | `false` | Marks today in the calendar. |
| `IsDropDownOpen` | `bool` | `false` | Shows the calendar. |
| `CalendarStyle` | `Style` | `null` | The style of the calendar. |

### Keyboard and automation

- Click a day, or press Enter or Space on a day, to accept it and close.
- Escape closes the calendar and restores the date it had when it opened.
- A click outside the popup closes it.
- The picker itself handles no keys. Tab to the button to open the calendar.

The automation control type is `Custom`, named "date picker". It offers the expand and collapse pattern and the value pattern. The calendar is an automation child only while it is open.

### Exceptions and edge cases

| Exception | Condition |
| --- | --- |
| `ArgumentOutOfRangeException` | You set `SelectedDate` to a blackout date or a date outside the range. |
| `ArgumentOutOfRangeException` | You add a blackout range that holds the selected date. |
| `ArgumentException` | `SelectedDateFormat` or `FirstDayOfWeek` is not a defined value. |

If you change the range so that it excludes the selected date, `SelectedDate` becomes `null`. Setting `Text` to an empty string also clears it.

### Differences from WPF

- WPF checks typed text when you press Enter or leave the box. RPF checks every change.
- Alt+Down does not open the calendar.
- The placeholder is always English.

### Source

- `src/RPF.PresentationFramework/Controls/DatePicker.cs`
- `src/RPF.PresentationFramework/Controls/DatePicker.Properties.cs`
- `src/RPF.PresentationFramework/Controls/DatePicker.CalendarInteraction.cs`
- `src/RPF.PresentationFramework/DatePickerTextBox.cs`

## See also

- [Calendar](calendar.md)
- [TextBox](text-box.md)
