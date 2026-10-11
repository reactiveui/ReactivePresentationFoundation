// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using Calendar = System.Windows.Controls.Calendar;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a day, month or year of a <see cref="Calendar"/> to UI Automation.</summary>
/// <remarks>
/// RPF calendars do not create a button per date. The peer is therefore computed from the calendar state: it is "realized" while
/// the calendar currently displays its date in its mode, its grid position is derived from the display date and first day of the
/// week, and the properties that WPF forwards to the button peer return neutral values (no bounds, offscreen) or throw
/// <see cref="ElementNotAvailableException"/> while the date is not displayed. Invoking the peer runs synchronously, and the
/// column headers of the table item are not exposed because the calendar has no day-title elements.
/// </remarks>
[SuppressMessage("Usage", "SST2318", Justification = "WPF forwards these members to the button peer and the date-only peer returns the same neutral value for each.")]
[SuppressMessage("Usage", "SST1451", Justification = "Calendar dates carry no time zone; they are dates in the calendar's own frame.")]
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical calendar contract.")]
public sealed class DateTimeAutomationPeer : AutomationPeer, IInvokeProvider, ISelectionItemProvider, ITableItemProvider, IVirtualizedItemProvider
{
    /// <summary>Stores the calendar that contains the date.</summary>
    private readonly Calendar _calendar;

    /// <summary>Initializes a new instance of the <see cref="DateTimeAutomationPeer"/> class.</summary>
    /// <param name="date">The date that the peer represents.</param>
    /// <param name="owningCalendar">The calendar that contains the date.</param>
    /// <param name="buttonMode">The mode in which the date is displayed.</param>
    internal DateTimeAutomationPeer(DateTime date, Calendar owningCalendar, CalendarMode buttonMode)
    {
        ArgumentNullException.ThrowIfNull(owningCalendar);
        _calendar = owningCalendar;
        ButtonMode = buttonMode;
        Date = CalendarGrid.Normalize(buttonMode, date);
    }

    /// <inheritdoc/>
    int IGridItemProvider.Column => RequireIndex() % CalendarGrid.GetColumnCount(ButtonMode);

    /// <inheritdoc/>
    int IGridItemProvider.ColumnSpan => RequireDisplayed(1);

    /// <inheritdoc/>
    IRawElementProviderSimple? IGridItemProvider.ContainingGrid => GetCalendarProvider();

    /// <inheritdoc/>
    int IGridItemProvider.Row => RequireIndex() / CalendarGrid.GetColumnCount(ButtonMode);

    /// <inheritdoc/>
    int IGridItemProvider.RowSpan => RequireDisplayed(1);

    /// <inheritdoc/>
    bool ISelectionItemProvider.IsSelected => IsDayButton && _calendar.SelectedDates.Contains(Date);

    /// <inheritdoc/>
    IRawElementProviderSimple? ISelectionItemProvider.SelectionContainer => GetCalendarProvider();

    /// <summary>Gets the date, normalised to the first day of the day, month or year, that the peer represents.</summary>
    internal DateTime Date { get; }

    /// <summary>Gets the mode in which the date is displayed.</summary>
    internal CalendarMode ButtonMode { get; }

    /// <summary>Gets a value indicating whether the peer represents a day rather than a month or year.</summary>
    internal bool IsDayButton => ButtonMode == CalendarMode.Month;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        var displayed = GetIndex() >= 0;
        return patternInterface switch
        {
            PatternInterface.Invoke or PatternInterface.GridItem when displayed => this,
            PatternInterface.TableItem when displayed && IsDayButton => this,
            PatternInterface.SelectionItem => this,
            PatternInterface.VirtualizedItem when !displayed => this,
            _ => null,
        };
    }

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        if (GetIndex() < 0 || !IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        if (IsDayButton)
        {
            SelectDay();
            return;
        }

        _calendar.SetCurrentValue(Calendar.DisplayDateProperty, Date);
        _calendar.SetCurrentValue(Calendar.DisplayModeProperty, (CalendarMode)((int)ButtonMode - 1));
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.AddToSelection()
    {
        if (((ISelectionItemProvider)this).IsSelected || !IsDayButton || !EnsureSelection())
        {
            return;
        }

        if (_calendar.SelectionMode == CalendarSelectionMode.SingleDate)
        {
            _calendar.SelectedDate = Date;
            return;
        }

        _calendar.SelectedDates.Add(Date);
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection()
    {
        _ = IsDayButton && ((ISelectionItemProvider)this).IsSelected && _calendar.SelectedDates.Remove(Date);
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.Select()
    {
        if (IsDayButton)
        {
            SelectDay();
            return;
        }

        if (GetIndex() < 0 || !_calendar.IsEnabled)
        {
            return;
        }

        _ = _calendar.Focus();
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[]? ITableItemProvider.GetColumnHeaderItems() => null;

    /// <inheritdoc/>
    IRawElementProviderSimple[]? ITableItemProvider.GetRowHeaderItems() => null;

    /// <inheritdoc/>
    void IVirtualizedItemProvider.Realize()
    {
        _calendar.DisplayMode = ButtonMode;
        _calendar.DisplayDate = Date;
    }

    /// <inheritdoc/>
    internal override AutomationPeer? ResolveParent() => UIElementAutomationPeer.CreatePeerForElement(_calendar);

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore() => RequireDisplayed(string.Empty);

    /// <inheritdoc/>
    protected override string GetAccessKeyCore() => RequireDisplayed(string.Empty);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

    /// <inheritdoc/>
    protected override string GetAutomationIdCore() => RequireDisplayed(ButtonMode + Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture));

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore() => RequireDisplayed(Rect.Empty);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => RequireDisplayed<List<AutomationPeer>>([]);

    /// <inheritdoc/>
    protected override string GetClassNameCore() => IsDayButton ? nameof(CalendarDayButton) : nameof(CalendarButton);

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => RequireDisplayed(new Point(double.NaN, double.NaN));

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var text = CalendarGrid.FormatName(CalendarMode.Month, Date);
        return IsDayButton && _calendar.BlackoutDates.Contains(Date) ? $"{text} - blackout date" : text;
    }

    /// <inheritdoc/>
    protected override string GetItemStatusCore() => RequireDisplayed(string.Empty);

    /// <inheritdoc/>
    protected override string GetItemTypeCore() => RequireDisplayed(string.Empty);

    /// <inheritdoc/>
    protected override AutomationPeer? GetLabeledByCore() => RequireDisplayed<AutomationPeer?>(null);

    /// <inheritdoc/>
    protected override AutomationLiveSetting GetLiveSettingCore() => RequireDisplayed(AutomationLiveSetting.Off);

    /// <inheritdoc/>
    protected override string GetLocalizedControlTypeCore() => IsDayButton ? "calendar day button" : "calendar button";

    /// <inheritdoc/>
    protected override string GetNameCore() => CalendarGrid.FormatName(ButtonMode, Date);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => RequireDisplayed(AutomationOrientation.None);

    /// <inheritdoc/>
    protected override int GetPositionInSetCore() => RequireDisplayed(0);

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore() => RequireDisplayed(0);

    /// <inheritdoc/>
    protected override AutomationHeadingLevel GetHeadingLevelCore() => RequireDisplayed(AutomationHeadingLevel.None);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => RequireDisplayed(_calendar.IsKeyboardFocusWithin && CalendarGrid.Normalize(ButtonMode, _calendar.DisplayDate) == Date);

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => RequireDisplayed(true);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => RequireDisplayed(true);

    /// <inheritdoc/>
    protected override bool IsDialogCore() => RequireDisplayed(false);

    /// <inheritdoc/>
    protected override bool IsEnabledCore() => RequireDisplayed(_calendar.IsEnabled && !(IsDayButton && _calendar.BlackoutDates.Contains(Date)));

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => RequireDisplayed(_calendar.Focusable && IsEnabledCore());

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => RequireDisplayed(true);

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => RequireDisplayed(false);

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore() => RequireDisplayed(false);

    /// <inheritdoc/>
    protected override void SetFocusCore() => _ = RequireDisplayed(_calendar.Focus());

    /// <summary>Gets the cell index of the date in the displayed grid.</summary>
    /// <returns>The zero-based index, or -1 when the date is not displayed.</returns>
    private int GetIndex() => CalendarGrid.IndexOf(_calendar, ButtonMode, Date);

    /// <summary>Gets the cell index of the date in the displayed grid, or throws when the date is not displayed.</summary>
    /// <returns>The zero-based index.</returns>
    private int RequireIndex() => GetIndex() is var index and >= 0 ? index : throw new ElementNotAvailableException();

    /// <summary>Gets the provider of the calendar peer.</summary>
    /// <returns>The provider, or null when the calendar has no peer.</returns>
    private IRawElementProviderSimple? GetCalendarProvider() => UIElementAutomationPeer.CreatePeerForElement(_calendar) is { } peer ? ProviderFromPeer(peer) : null;

    /// <summary>Throws unless the date is displayed, and then returns a value.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value to return.</param>
    /// <returns>The value.</returns>
    private T RequireDisplayed<T>(T value) => GetIndex() >= 0 ? value : throw new ElementNotAvailableException();

    /// <summary>Checks that the calendar allows selecting dates and that the date is not blacked out.</summary>
    /// <returns>True when the date can be selected.</returns>
    private bool EnsureSelection()
    {
        if (_calendar.SelectionMode == CalendarSelectionMode.None)
        {
            return false;
        }

        return !_calendar.BlackoutDates.Contains(Date) ? true : throw new ElementNotEnabledException();
    }

    /// <summary>Selects the day as the only selected date, the way clicking its button does.</summary>
    private void SelectDay()
    {
        if (!EnsureSelection())
        {
            return;
        }

        if (_calendar.SelectionMode == CalendarSelectionMode.SingleDate)
        {
            _calendar.SelectedDate = Date;
            return;
        }

        _calendar.SelectedDates.Clear();
        _calendar.SelectedDates.Add(Date);
    }
}
