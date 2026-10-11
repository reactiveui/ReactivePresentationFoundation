// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Automation.Provider;
using Calendar = System.Windows.Controls.Calendar;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes <see cref="Calendar"/> types to UI Automation.</summary>
/// <remarks>
/// RPF calendars have no template with a button per date, so the children of the peer are <see cref="DateTimeAutomationPeer"/>
/// instances for the cells of the grid that the current <see cref="Calendar.DisplayMode"/> shows. The previous, header and next
/// buttons and the day titles are not exposed, so the table pattern reports no column or row headers.
/// <see cref="IItemContainerProvider.FindItemByProperty"/> supports the name, selection and control type properties and a property id of 0.
/// </remarks>
[SuppressMessage("Usage", "SST1451", Justification = "Calendar dates carry no time zone; they are dates in the calendar's own frame.")]
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical calendar contract.")]
public sealed class CalendarAutomationPeer : FrameworkElementAutomationPeer, IMultipleViewProvider, ISelectionProvider, ITableProvider, IItemContainerProvider
{
    /// <summary>The identifier of the control type of a button.</summary>
    private const int ButtonControlTypeId = 50_000 + (int)AutomationControlType.Button;

    /// <summary>The number of display modes.</summary>
    private const int ModeCount = 3;

    /// <summary>The number of cached date peers above which peers that are not displayed are discarded.</summary>
    private const int MaxCachedPeers = 256;

    /// <summary>Caches the date peers so a date keeps the same peer while it is requested.</summary>
    private readonly Dictionary<(CalendarMode Mode, DateTime Date), DateTimeAutomationPeer> _dateTimePeers = [];

    /// <summary>Initializes a new instance of the <see cref="CalendarAutomationPeer"/> class.</summary>
    /// <param name="owner">The <see cref="Calendar"/> to associate with this peer.</param>
    public CalendarAutomationPeer(Calendar owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    int IGridProvider.ColumnCount => CalendarGrid.GetColumnCount(OwningCalendar.DisplayMode);

    /// <inheritdoc/>
    int IGridProvider.RowCount => CalendarGrid.GetRowCount(OwningCalendar.DisplayMode);

    /// <inheritdoc/>
    int IMultipleViewProvider.CurrentView => (int)OwningCalendar.DisplayMode;

    /// <inheritdoc/>
    bool ISelectionProvider.CanSelectMultiple => OwningCalendar.SelectionMode is CalendarSelectionMode.SingleRange or CalendarSelectionMode.MultipleRange;

    /// <inheritdoc/>
    bool ISelectionProvider.IsSelectionRequired => false;

    /// <inheritdoc/>
    RowOrColumnMajor ITableProvider.RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    /// <summary>Gets the calendar that this peer describes.</summary>
    private Calendar OwningCalendar => (Calendar)Owner;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Grid or PatternInterface.Table or PatternInterface.MultipleView or PatternInterface.Selection or PatternInterface.ItemContainer => this,
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    IRawElementProviderSimple? IGridProvider.GetItem(int row, int column)
    {
        var mode = OwningCalendar.DisplayMode;
        if (row < 0 || row >= CalendarGrid.GetRowCount(mode) || column < 0 || column >= CalendarGrid.GetColumnCount(mode))
        {
            return null;
        }

        return CalendarGrid.GetDate(OwningCalendar, mode, (row * CalendarGrid.GetColumnCount(mode)) + column) is { } date ? GetProvider(date, mode) : null;
    }

    /// <inheritdoc/>
    int[] IMultipleViewProvider.GetSupportedViews() => [(int)CalendarMode.Month, (int)CalendarMode.Year, (int)CalendarMode.Decade];

    /// <inheritdoc/>
    string IMultipleViewProvider.GetViewName(int viewId) => (CalendarMode)viewId switch
    {
        CalendarMode.Month => "Month",
        CalendarMode.Year => "Year",
        CalendarMode.Decade => "Decade",
        _ => string.Empty,
    };

    /// <inheritdoc/>
    void IMultipleViewProvider.SetCurrentView(int viewId)
    {
        if (viewId is < 0 or >= ModeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(viewId));
        }

        OwningCalendar.DisplayMode = (CalendarMode)viewId;
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[]? ISelectionProvider.GetSelection()
    {
        var selected = OwningCalendar.SelectedDates;
        if (selected.Count == 0)
        {
            return null;
        }

        var providers = new IRawElementProviderSimple[selected.Count];
        for (var index = 0; index < providers.Length; index++)
        {
            providers[index] = GetProvider(selected[index], CalendarMode.Month)!;
        }

        return providers;
    }

    /// <inheritdoc/>
    IRawElementProviderSimple[]? ITableProvider.GetColumnHeaders() => null;

    /// <inheritdoc/>
    IRawElementProviderSimple[]? ITableProvider.GetRowHeaders() => null;

    /// <inheritdoc/>
    IRawElementProviderSimple? IItemContainerProvider.FindItemByProperty(IRawElementProviderSimple? startAfter, int propertyId, object? value)
    {
        DateTimeAutomationPeer? start = null;
        if (startAfter is not null)
        {
            start = PeerFromProvider(startAfter) as DateTimeAutomationPeer ?? throw new InvalidOperationException("The start item is not a date of the calendar.");
        }

        var isSelected = propertyId == SelectionItemPatternIdentifiers.IsSelectedProperty.Id;
        var mode = isSelected ? CalendarMode.Month : start?.ButtonMode ?? OwningCalendar.DisplayMode;
        return FindNextDate(start, mode, propertyId, value) is { } date ? GetProvider(date, mode) : null;
    }

    /// <summary>Raises the selection item events for the dates that a selection change added and removed.</summary>
    /// <param name="removed">The dates that were deselected.</param>
    /// <param name="added">The dates that were selected.</param>
    internal void RaiseSelectionEvents(DateTime[] removed, DateTime[] added)
    {
        if (!ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected))
        {
            return;
        }

        var single = OwningCalendar.SelectedDates.Count == 1 && added.Length == 1;
        var addedEvent = single ? AutomationEvents.SelectionItemPatternOnElementSelected : AutomationEvents.SelectionItemPatternOnElementAddedToSelection;
        for (var index = 0; index < added.Length; index++)
        {
            GetOrCreatePeer(added[index], CalendarMode.Month).RaiseAutomationEvent(addedEvent);
        }

        for (var index = 0; index < removed.Length; index++)
        {
            GetOrCreatePeer(removed[index], CalendarMode.Month).RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
        }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Calendar;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var mode = OwningCalendar.DisplayMode;
        var count = CalendarGrid.GetRowCount(mode) * CalendarGrid.GetColumnCount(mode);
        if (_dateTimePeers.Count > MaxCachedPeers)
        {
            _dateTimePeers.Clear();
        }

        var peers = new List<AutomationPeer>(count);
        for (var index = 0; index < count; index++)
        {
            if (CalendarGrid.GetDate(OwningCalendar, mode, index) is { } date)
            {
                peers.Add(GetOrCreatePeer(date, mode));
            }
        }

        return peers;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        _ = Owner.Focusable && Owner.Focus() ? true : throw new InvalidOperationException("The calendar could not receive focus.");
    }

    /// <summary>Parses the value of a name search.</summary>
    /// <param name="name">The name to parse.</param>
    /// <param name="start">The peer to start after.</param>
    /// <returns>The date that the name identifies.</returns>
    private static DateTime? ParseName(string? name, DateTimeAutomationPeer? start)
    {
        if (!DateTime.TryParse(name, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed) || (start is not null && parsed <= start.Date))
        {
            throw new InvalidOperationException("The name is not a date after the start item.");
        }

        return parsed;
    }

    /// <summary>Finds the next date that matches a property search.</summary>
    /// <param name="start">The peer to start after, or null.</param>
    /// <param name="mode">The mode of the dates to search.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="value">The value to match.</param>
    /// <returns>The next date, or null when there is none.</returns>
    private DateTime? FindNextDate(DateTimeAutomationPeer? start, CalendarMode mode, int propertyId, object? value)
    {
        if (propertyId == SelectionItemPatternIdentifiers.IsSelectedProperty.Id)
        {
            return GetNextSelectedDate(start, value is true);
        }

        if (propertyId == AutomationElementIdentifiers.NameProperty.Id)
        {
            return ParseName(value as string, start);
        }

        if (propertyId != 0 && propertyId != AutomationElementIdentifiers.ControlTypeProperty.Id)
        {
            throw new ArgumentException("The property is not supported for finding dates.", nameof(propertyId));
        }

        return propertyId != 0 && value is not ButtonControlTypeId ? null : GetNextDate(start, mode);
    }

    /// <summary>Finds the date after another date at the granularity of a mode.</summary>
    /// <param name="start">The peer to start after, or null to start at the display date.</param>
    /// <param name="mode">The mode.</param>
    /// <returns>The next date, or null when there is none.</returns>
    private DateTime? GetNextDate(DateTimeAutomationPeer? start, CalendarMode mode)
    {
        var from = start?.Date ?? OwningCalendar.DisplayDate;
        try
        {
            return mode switch
            {
                CalendarMode.Month => from.AddDays(1),
                CalendarMode.Year => from.AddMonths(1),
                _ => from.AddYears(1),
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>Finds the next date whose selected state matches a value.</summary>
    /// <param name="start">The peer to start after, or null to start at the display date.</param>
    /// <param name="isSelected">The required selected state.</param>
    /// <returns>The next date, or null when there is none.</returns>
    private DateTime? GetNextSelectedDate(DateTimeAutomationPeer? start, bool isSelected)
    {
        var from = (start?.Date ?? OwningCalendar.DisplayDate).Date;
        var selected = OwningCalendar.SelectedDates;
        if (!isSelected)
        {
            for (var next = from; next < DateTime.MaxValue.Date;)
            {
                next = next.AddDays(1);
                if (!selected.Contains(next))
                {
                    return next;
                }
            }

            return null;
        }

        DateTime? found = null;
        for (var index = 0; index < selected.Count; index++)
        {
            if (selected[index] > from && (found is null || selected[index] < found))
            {
                found = selected[index];
            }
        }

        return found;
    }

    /// <summary>Gets the provider of the peer of a date.</summary>
    /// <param name="date">The date.</param>
    /// <param name="mode">The mode in which the date is displayed.</param>
    /// <returns>The provider.</returns>
    private IRawElementProviderSimple? GetProvider(DateTime date, CalendarMode mode) => ProviderFromPeer(GetOrCreatePeer(date, mode));

    /// <summary>Gets the cached peer of a date, creating it when it does not exist yet.</summary>
    /// <param name="date">The date.</param>
    /// <param name="mode">The mode in which the date is displayed.</param>
    /// <returns>The peer.</returns>
    private DateTimeAutomationPeer GetOrCreatePeer(DateTime date, CalendarMode mode)
    {
        var key = (mode, CalendarGrid.Normalize(mode, date));
        ref var peer = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_dateTimePeers, key, out _);
        return peer ??= new(date, OwningCalendar, mode);
    }
}
