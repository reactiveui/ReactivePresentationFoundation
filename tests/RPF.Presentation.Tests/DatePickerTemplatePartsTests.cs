// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
#if NATIVE_WPF
using TUnit.Core.Executors;
#endif
using Calendar = System.Windows.Controls.Calendar;

namespace RPF.Presentation.Tests;

/// <summary>Checks custom DatePicker template part ownership against genuine WPF.</summary>
#if NATIVE_WPF
[STAThreadExecutor]
#endif
public sealed class DatePickerTemplatePartsTests
{
    /// <summary>The popup template part name.</summary>
    internal const string PopupPartName = "PART_Popup";

    /// <summary>The dropdown button template part name.</summary>
    private const string ButtonPartName = "PART_Button";

    /// <summary>The selected date used by event sequencing checks.</summary>
    private const string SelectionDateText = "2026-11-14";

    /// <summary>The native notifications raised by picker-originated selection.</summary>
    private const int PickerSelectionNotifications = 2;

    /// <summary>The native notifications after replacing an initial calendar selection.</summary>
    private const int ReplacedSelectionNotifications = 3;

    /// <summary>The native notifications after replacing and then clearing selection.</summary>
    private const int ClearedSelectionNotifications = 4;

    /// <summary>The selected day's offset from the displayed month's first day.</summary>
    private const int SelectedDayOffset = 10;

    /// <summary>Checks changing the open property without a popup does not report a presentation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingPopupDoesNotRaiseCalendarEvents()
    {
        var picker = new DatePicker();
        var opened = 0;
        var closed = 0;
        picker.CalendarOpened += (_, _) => opened++;
        picker.CalendarClosed += (_, _) => closed++;
        picker.IsDropDownOpen = true;
        await Assert.That(picker.IsDropDownOpen).IsTrue();
        picker.IsDropDownOpen = false;
        await Assert.That(opened).IsEqualTo(0);
        await Assert.That(closed).IsEqualTo(0);
    }

    /// <summary>Checks the internal calendar replaces template popup content without changing placement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplyTemplateInstallsCalendarInPopup()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        await Assert.That(popup.Child).IsTypeOf<Calendar>();
        await Assert.That(popup.PlacementTarget).IsNull();
        await Assert.That(popup.StaysOpen).IsTrue();
        await Assert.That(popup.IsOpen).IsFalse();
    }

    /// <summary>Checks retemplating releases the old popup's calendar and reuses the same calendar.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplaceTemplateReleasesOldPopupChild()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var previous = (Popup)picker.Template.FindName(PopupPartName, picker);
        var calendar = previous.Child;
        picker.Template = CreateTemplate();
        _ = picker.ApplyTemplate();
        var current = (Popup)picker.Template.FindName(PopupPartName, picker);
        await Assert.That(previous.Child).IsNull();
        await Assert.That(current.Child).IsSameReferenceAs(calendar);
    }

    /// <summary>Checks a button-only template toggles the requested dropdown state once per click.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonOnlyTemplateTogglesDropDown()
    {
        var picker = new DatePicker { Template = CreateTemplate(false) };
        _ = picker.ApplyTemplate();
        var button = (Button)picker.Template.FindName(ButtonPartName, picker);
        button.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(picker.IsDropDownOpen).IsTrue();
        button.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(picker.IsDropDownOpen).IsFalse();
    }

    /// <summary>Checks a replaced template's button can no longer change the picker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplaceTemplateDetachesOldButton()
    {
        var picker = new DatePicker { Template = CreateTemplate(false) };
        _ = picker.ApplyTemplate();
        var previous = (Button)picker.Template.FindName(ButtonPartName, picker);
        picker.Template = CreateTemplate(false);
        _ = picker.ApplyTemplate();
        previous.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(picker.IsDropDownOpen).IsFalse();
        var current = (Button)picker.Template.FindName(ButtonPartName, picker);
        current.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(picker.IsDropDownOpen).IsTrue();
    }

    /// <summary>Checks popup notifications publish the picker state before its calendar events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupNotificationsSynchronizeStateAndEvents()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (NotificationPopup)picker.Template.FindName(PopupPartName, picker);
        var opened = 0;
        var closed = 0;
        var openState = false;
        var closedState = true;
        picker.CalendarOpened += (_, _) =>
        {
            opened++;
            openState = picker.IsDropDownOpen;
        };
        picker.CalendarClosed += (_, _) =>
        {
            closed++;
            closedState = picker.IsDropDownOpen;
        };
        popup.NotifyOpened();
        await Assert.That(picker.IsDropDownOpen).IsTrue();
        popup.NotifyClosed();
        await Assert.That(picker.IsDropDownOpen).IsFalse();
        await Assert.That(opened).IsEqualTo(1);
        await Assert.That(closed).IsEqualTo(1);
        await Assert.That(openState).IsTrue();
        await Assert.That(closedState).IsFalse();
    }

    /// <summary>Checks a replaced popup no longer publishes picker calendar events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplaceTemplateDetachesPopupNotifications()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var previous = (NotificationPopup)picker.Template.FindName(PopupPartName, picker);
        picker.Template = CreateTemplate();
        _ = picker.ApplyTemplate();
        var events = 0;
        picker.CalendarOpened += (_, _) => events++;
        picker.CalendarClosed += (_, _) => events++;
        previous.NotifyOpened();
        previous.NotifyClosed();
        await Assert.That(events).IsEqualTo(0);
        await Assert.That(picker.IsDropDownOpen).IsFalse();
    }

    /// <summary>Checks opening an unhosted picker requests a popup without reporting it as presented.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedPopupDefersPresentation()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        var events = 0;
        picker.CalendarOpened += (_, _) => events++;
        picker.CalendarClosed += (_, _) => events++;
        picker.IsDropDownOpen = true;
        await Assert.That(popup.IsOpen).IsFalse();
        await Assert.That((bool)popup.ReadLocalValue(Popup.IsOpenProperty)).IsTrue();
        await Assert.That(events).IsEqualTo(0);
        picker.IsDropDownOpen = false;
        await Assert.That(popup.IsOpen).IsFalse();
        await Assert.That(events).IsEqualTo(0);
    }

    /// <summary>Checks closing before load retains WPF's coerced popup request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseBeforeLoadRetainsCoercedPopupRequest()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        picker.IsDropDownOpen = true;
        picker.IsDropDownOpen = false;
        await Assert.That(popup.IsOpen).IsFalse();
        await Assert.That((bool)popup.ReadLocalValue(Popup.IsOpenProperty)).IsTrue();
        await Assert.That(picker.IsDropDownOpen).IsFalse();
    }

    /// <summary>Checks a pending open follows the replacement template while releasing the old child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplaceTemplateBeforeLoadRetainsRequestedOpen()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var previous = (Popup)picker.Template.FindName(PopupPartName, picker);
        var calendar = previous.Child;
        picker.IsDropDownOpen = true;
        picker.Template = CreateTemplate();
        _ = picker.ApplyTemplate();
        var current = (Popup)picker.Template.FindName(PopupPartName, picker);
        await Assert.That(previous.Child).IsNull();
        await Assert.That(previous.IsOpen).IsFalse();
        await Assert.That(current.Child).IsSameReferenceAs(calendar);
        await Assert.That(current.IsOpen).IsFalse();
        await Assert.That((bool)current.ReadLocalValue(Popup.IsOpenProperty)).IsTrue();
        await Assert.That(picker.IsDropDownOpen).IsTrue();
    }

    /// <summary>Checks the popup itself defers visual-tree presentation without a DatePicker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentedPopupRetainsCoercedOpenRequest()
    {
        var popup = new Popup();
        var grid = new Grid();
        _ = grid.Children.Add(popup);
        popup.IsOpen = true;
        await Assert.That(popup.IsOpen).IsFalse();
        await Assert.That((bool)popup.ReadLocalValue(Popup.IsOpenProperty)).IsTrue();
        popup.IsOpen = false;
        await Assert.That((bool)popup.ReadLocalValue(Popup.IsOpenProperty)).IsFalse();
    }

    /// <summary>Checks calendar edits and picker edits preserve the native event sequence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CalendarSelectionUpdatesPickerAndText()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        var calendar = (Calendar)popup.Child!;
        var selected = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
        var changes = 0;
        picker.SelectedDateChanged += (_, _) => changes++;
        calendar.SelectedDate = selected;
        await Assert.That(picker.SelectedDate).IsEqualTo(selected);
        await Assert.That(picker.Text).IsEqualTo(selected.ToString("d", CultureInfo.CurrentCulture));
        await Assert.That(changes).IsEqualTo(1);
        picker.SelectedDate = selected.AddDays(1);
        await Assert.That(calendar.SelectedDate).IsEqualTo(selected.AddDays(1));
        await Assert.That(changes).IsEqualTo(ReplacedSelectionNotifications);
        calendar.SelectedDate = null;
        await Assert.That(picker.SelectedDate).IsNull();
        await Assert.That(picker.Text).IsEqualTo(selected.AddDays(1).ToString("d", CultureInfo.CurrentCulture));
        await Assert.That(changes).IsEqualTo(ClearedSelectionNotifications);
    }

    /// <summary>Checks display navigation travels in both directions through template replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CalendarNavigationSurvivesTemplateReplacement()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        var calendar = (Calendar)popup.Child!;
        var displayed = DateTime.Parse("2026-06-17", CultureInfo.InvariantCulture);
        picker.DisplayDate = displayed;
        await Assert.That(calendar.DisplayDate).IsEqualTo(displayed);
        calendar.DisplayDate = displayed.AddMonths(1);
        await Assert.That(picker.DisplayDate).IsEqualTo(displayed.AddMonths(1));
        picker.Template = CreateTemplate();
        _ = picker.ApplyTemplate();
        calendar.DisplayDate = displayed.AddMonths(PickerSelectionNotifications);
        await Assert.That(picker.DisplayDate).IsEqualTo(displayed.AddMonths(PickerSelectionNotifications));
        var changes = 0;
        picker.SelectedDateChanged += (_, _) => changes++;
        calendar.SelectedDate = displayed;
        await Assert.That(picker.SelectedDate).IsEqualTo(displayed);
        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>Checks selection handlers can replace a selected date without stale calendar state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantPickerSelectionLeavesCalendarAtLatestDate()
    {
        var picker = new DatePicker { Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        var calendar = (Calendar)popup.Child!;
        var selected = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
        var replacement = selected.AddDays(1);
        var changes = 0;
        picker.SelectedDateChanged += (_, _) =>
        {
            changes++;
            if (picker.SelectedDate != selected)
            {
                return;
            }

            picker.SelectedDate = replacement;
        };
        calendar.SelectedDate = selected;
        await Assert.That(picker.SelectedDate).IsEqualTo(replacement);
        await Assert.That(calendar.SelectedDate).IsEqualTo(replacement);
        await Assert.That(changes).IsEqualTo(ReplacedSelectionNotifications);
    }

    /// <summary>Checks selection event payloads and published state with and without a text editor.</summary>
    /// <param name="textBox">Whether the custom template provides a date editor.</param>
    /// <param name="reenter">Whether the first selection handler replaces the selected date.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task SelectionEventPayloadMatrix(bool textBox, bool reenter)
    {
        var picker = new DatePicker { Template = CreateTemplate(true, textBox) };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        var calendar = (Calendar)popup.Child!;
        var selected = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
        var replacement = selected.AddDays(1);
        var changes = new List<string>();
        var correctSources = true;
        picker.SelectedDateChanged += (sender, args) =>
        {
            var removed = args.RemovedItems.Count == 0 ? string.Empty : ((DateTime)args.RemovedItems[0]!).Day.ToString(CultureInfo.InvariantCulture);
            var added = args.AddedItems.Count == 0 ? string.Empty : ((DateTime)args.AddedItems[0]!).Day.ToString(CultureInfo.InvariantCulture);
            changes.Add($"{removed}>{added}:{picker.SelectedDate?.Day}/{calendar.SelectedDate?.Day}");
            correctSources &= ReferenceEquals(sender, picker) && ReferenceEquals(args.Source, picker);
            correctSources &= args.RemovedItems.Count <= 1 && args.AddedItems.Count <= 1;
            if (!reenter || picker.SelectedDate != selected)
            {
                return;
            }

            picker.SelectedDate = replacement;
        };
        calendar.SelectedDate = selected;
        if (!reenter)
        {
            picker.SelectedDate = replacement;
        }

        calendar.SelectedDate = null;
        await Assert.That(changes).IsEquivalentTo([">14:14/14", "14>15:15/15", "14>15:15/15", "15>:/"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(correctSources).IsTrue();
        await Assert.That(picker.Text).IsEqualTo(textBox ? string.Empty : replacement.ToString("d", CultureInfo.CurrentCulture));
    }

    /// <summary>Checks initial picker-originated selection preserves native coercion notifications.</summary>
    /// <param name="text">Whether selection is supplied through text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitialPickerSelectionEventSequence(bool text)
    {
        var picker = new DatePicker { SelectedDateFormat = DatePickerFormat.Short };
        var selected = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
        var changes = 0;
        picker.SelectedDateChanged += (_, _) => changes++;
        if (text)
        {
            picker.Text = selected.ToString("d", CultureInfo.CurrentCulture);
        }
        else
        {
            picker.SelectedDate = selected;
        }

        await Assert.That(changes).IsEqualTo(PickerSelectionNotifications);
        picker.SelectedDate = null;
        await Assert.That(picker.Text).IsEqualTo(selected.ToString("d", CultureInfo.CurrentCulture));
    }

    /// <summary>Checks selecting another day in the displayed month preserves its navigation anchor.</summary>
    /// <param name="calendarSelection">Whether selection originates in the calendar.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SameMonthSelectionPreservesDisplayDate(bool calendarSelection)
    {
        var displayed = DateTime.Parse("2026-06-01", CultureInfo.InvariantCulture);
        var selected = displayed.AddDays(SelectedDayOffset);
        var picker = new DatePicker { DisplayDate = displayed, Template = CreateTemplate() };
        _ = picker.ApplyTemplate();
        var popup = (Popup)picker.Template.FindName(PopupPartName, picker);
        var calendar = (Calendar)popup.Child!;
        if (calendarSelection)
        {
            calendar.SelectedDate = selected;
        }
        else
        {
            picker.SelectedDate = selected;
        }

        await Assert.That(picker.DisplayDate).IsEqualTo(displayed);
        await Assert.That(calendar.DisplayDate).IsEqualTo(displayed);
    }

    /// <summary>Creates a template containing the parts under investigation.</summary>
    /// <param name="popup">Whether to include the popup part.</param>
    /// <param name="textBox">Whether to include the date editor part.</param>
    /// <returns>The custom template.</returns>
    internal static ControlTemplate CreateTemplate(bool popup = true, bool textBox = false)
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(new(typeof(Button), ButtonPartName));
        if (textBox)
        {
            root.AppendChild(new(typeof(DatePickerTextBox), "PART_TextBox"));
        }

        if (popup)
        {
            var popupFactory = new FrameworkElementFactory(typeof(NotificationPopup), PopupPartName);
            popupFactory.AppendChild(new(typeof(Border)));
            root.AppendChild(popupFactory);
        }

        return new(typeof(DatePicker)) { VisualTree = root };
    }

    /// <summary>Publishes popup lifecycle notifications without creating a native surface.</summary>
    public sealed class NotificationPopup : Popup
    {
        /// <summary>Publishes an opened notification.</summary>
        public void NotifyOpened() => OnOpened(EventArgs.Empty);

        /// <summary>Publishes a closed notification.</summary>
        public void NotifyClosed() => OnClosed(EventArgs.Empty);
    }
}
