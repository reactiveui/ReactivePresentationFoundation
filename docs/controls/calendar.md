# Calendar

[Docs](../README.md) > [Controls](README.md) > Calendar

**In one line:** a `Calendar` shows a month and lets the user pick one or more dates.

It is the current built-in WPF control for this. To save space, use a [DatePicker](date-picker.md), which opens a calendar in a drop-down.

> [!IMPORTANT]
> **Limit: create the calendar in C#.** The portable XAML compiler does not accept `Calendar` yet.

## Show a calendar

Declare a panel in XAML, then create the calendar in C#.

```xml
<StackPanel x:Name="Host">
    <TextBlock x:Name="StatusText" />
</StackPanel>
```

```csharp
var days = new Calendar();
days.SelectedDatesChanged += (_, _) =>
    StatusText.Text = days.SelectedDate?.ToLongDateString() ?? "No date";
Host.Children.Add(days);
```

`SelectedDate` is a `DateTime?`. It is `null` when nothing is picked.

![A calendar showing December 2026, with a header, a row of day names and six rows of days. The 15th is the selected date and the 25th is outlined as today.](../images/controls/calendar-month-view.jpg)

## Pick several dates

```csharp
days.SelectionMode = CalendarSelectionMode.MultipleRange;
```

| `SelectionMode` | The user can pick |
| --- | --- |
| `SingleDate` (default) | One day. |
| `SingleRange` | One run of days. |
| `MultipleRange` | Several runs of days. |
| `None` | Nothing. |

Read every picked day from `SelectedDates`.

## Block dates

A blocked date cannot be picked. Add blocked dates to `BlackoutDates`.

```csharp
days.BlackoutDates.AddDatesInPast();
days.BlackoutDates.Add(new CalendarDateRange(DateTime.Today.AddDays(10), DateTime.Today.AddDays(14)));
```

## Limit which months show

```csharp
days.DisplayDateStart = DateTime.Today;
days.DisplayDateEnd = DateTime.Today.AddMonths(6);
```

## Choose the first day of the week and the view

```csharp
days.FirstDayOfWeek = DayOfWeek.Monday;
days.DisplayMode = CalendarMode.Year;
```

`DisplayMode` is `Month`, `Year` or `Decade`.

## Members you use most

| Member | What it does |
| --- | --- |
| `SelectedDate`, `SelectedDates` | What is picked. |
| `DisplayDate` | The month on show. |
| `IsTodayHighlighted` | Marks today. |
| `SelectedDatesChanged` | Raised when the picked days change. |
| `DisplayDateChanged`, `DisplayModeChanged` | Raised when the view changes. |
| `CalendarDayButtonStyle` | Restyles the day buttons. |

## Observe the calendar reactively

This example shows the picked date in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable date = days.ObserveSelectedDate()
    .Subscribe(value => Title = value?.ToShortDateString() ?? "Pick a date");
Closed += (_, _) => date.Dispose();
```

`ObserveSelectedDatesChanged()`, `ObserveDisplayDate()`, `ObserveDisplayMode()` and `ObserveSelectionMode()` also exist.

## Go deeper

See the [`Calendar`](../reference/system-windows-controls.md#calendar-and-dates) and [calendar part](../reference/system-windows-controls-primitives.md#calendar-parts) reference rows.

### How it works

The template holds one `CalendarItem`. It builds 7 day titles, 42 day buttons and 12 month or year buttons once. Later changes update those buttons and do not rebuild them.

A click on the title goes from `Month` to `Year`, then to `Decade`. A click on a month or year button goes back one step.

| Mouse action on a day | `SingleDate` | `SingleRange` | `MultipleRange` |
| --- | --- | --- | --- |
| Click | Selects the day | Selects the day | Replaces all with the day |
| Ctrl and click | Toggles the day | Selects the day | Toggles the day |
| Shift and click | Selects the day | Range from the last day | Range from the last day |

Selection happens on button down. Ctrl and Shift together add a range in `MultipleRange`. Dragging does not select a range.

#### Events

When the selection changes, RPF updates `SelectedDates`, then `SelectedDate`. It then raises `SelectedDatesChanged`, a direct routed event. A change of `SelectionMode` clears the selection first, then raises `SelectionModeChanged`.

#### Keyboard

| Key | Effect |
| --- | --- |
| Left, Right | One day back or on. Right-to-left layout swaps them. |
| Up, Down | One week back or on. |
| Page Up, Page Down | One month, year or decade back or on. |
| Space or Enter on a day button | Selects it. |

Arrow keys move from `SelectedDate`, or from `DisplayDate` when nothing is selected. Shift does not extend a range. Home and End do nothing.

> [!WARNING]
> **Watch out: arrows and binding.** The arrow and page keys set `DisplayDate` and `SelectedDate` directly. This can remove a one-way binding on them.

> [!WARNING]
> **Watch out: arrows and limits.** An arrow key can select a day outside the display range. The range then grows to include it.

#### Automation

`CalendarAutomationPeer` offers the Grid, Table, Multiple View, Selection and Item Container patterns.

### Every option

| Property | Type | Default |
| --- | --- | --- |
| `DisplayDate` | `DateTime` | The day the class was first used |
| `DisplayDateStart`, `DisplayDateEnd` | `DateTime?` | `null` |
| `SelectedDate` | `DateTime?` | `null` |
| `FirstDayOfWeek` | `DayOfWeek` | From the culture |
| `IsTodayHighlighted` | `bool` | `true` |
| `DisplayMode` | `CalendarMode` | `Month` |
| `SelectionMode` | `CalendarSelectionMode` | `SingleDate` |
| `CalendarItemStyle`, `CalendarButtonStyle`, `CalendarDayButtonStyle` | `Style?` | `null` |

`SelectedDates` also has `AddRange(start, end)`. `BlackoutDates` has `Contains`, `ContainsAny` and `AddDatesInPast`.

Setting `Language` changes the month names and, if you did not set it, `FirstDayOfWeek`. The dates always use a Gregorian calendar.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `SelectedDate` set to a blocked date, or in `None` mode | `ArgumentOutOfRangeException` |
| A second date added in `SingleDate` mode | `InvalidOperationException` |
| `AddRange` in `SingleDate` or `None` mode | `InvalidOperationException` |
| A blackout range that holds a selected date | `ArgumentOutOfRangeException` |
| `DisplayMode`, `SelectionMode` or `FirstDayOfWeek` outside its enum | `ArgumentException` |
| `DisplayDate` outside the display range | Moved to the nearest limit. |
| `DisplayDateStart` or `End` that excludes a selected date | Widened to include it. |

`AddRange` stops at the first blocked day in `SingleRange`. In `MultipleRange` it skips blocked days. The collections keep the date part only. Change the collections on the UI thread.

### Extend or replace it

#### Template and visual states

| Part | Type | Control |
| --- | --- | --- |
| `PART_Root` | `Panel` | `Calendar` |
| `PART_CalendarItem` | `CalendarItem` | `Calendar` |
| `PART_HeaderButton`, `PART_PreviousButton`, `PART_NextButton` | `Button` | `CalendarItem` |
| `PART_MonthView`, `PART_YearView` | `Grid` | `CalendarItem` |

The day title template is a resource under `CalendarItem.DayTitleTemplateResourceKey`. Missing parts are ignored.

| Control | Visual states beyond the button states |
| --- | --- |
| `CalendarItem` | `Normal`, `Disabled` |
| `CalendarDayButton` | `Active`, `Inactive`, `RegularDay`, `Today`, `Selected`, `Unselected`, `NormalDay`, `BlackoutDay` |
| `CalendarButton` and `CalendarDayButton` | `CalendarButtonFocused`, `CalendarButtonUnfocused` |

### Source

- `src/RPF.PresentationFramework/Controls/Calendar.cs`
- `src/RPF.PresentationFramework/Controls/SelectedDatesCollection.cs`
- `src/RPF.PresentationFramework/Controls/Primitives/CalendarItem.Presentation.cs`
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/CalendarStyles.cs`

## See also

- [DatePicker](date-picker.md)
- [Styles and triggers](../fundamentals/styles-and-triggers.md)
