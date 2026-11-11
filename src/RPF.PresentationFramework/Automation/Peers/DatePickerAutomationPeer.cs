// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes <see cref="DatePicker"/> types to UI Automation.</summary>
/// <remarks>
/// The drop-down calendar is exposed as a child only while <see cref="DatePicker.IsDropDownOpen"/> is true.
/// </remarks>
public sealed class DatePickerAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>Initializes a new instance of the <see cref="DatePickerAutomationPeer"/> class.</summary>
    /// <param name="owner">The <see cref="DatePicker"/> to associate with this peer.</param>
    public DatePickerAutomationPeer(DatePicker owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => OwningDatePicker.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    bool IValueProvider.IsReadOnly => false;

    /// <inheritdoc/>
    string IValueProvider.Value => OwningDatePicker.ToString();

    /// <summary>Gets the date picker that this peer describes.</summary>
    private DatePicker OwningDatePicker => (DatePicker)Owner;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface is PatternInterface.ExpandCollapse or PatternInterface.Value ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => OwningDatePicker.IsDropDownOpen = false;

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => OwningDatePicker.IsDropDownOpen = true;

    /// <inheritdoc/>
    void IValueProvider.SetValue(string? value) => OwningDatePicker.Text = value ?? string.Empty;

    /// <summary>Raises the value property changed event when the value differs.</summary>
    /// <param name="oldValue">The old value.</param>
    /// <param name="newValue">The new value.</param>
    internal void RaiseValuePropertyChangedEvent(string oldValue, string newValue)
    {
        if (oldValue == newValue)
        {
            return;
        }

        RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        var owner = OwningDatePicker;
        _ = owner.Focusable && (owner.Focus() || owner.TextBoxPart?.IsKeyboardFocused == true) ? true : throw new InvalidOperationException("The date picker could not receive focus.");
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore() ?? [];
        if (OwningDatePicker.IsDropDownOpen && UIElementAutomationPeer.CreatePeerForElement(OwningDatePicker.CalendarPart) is CalendarAutomationPeer peer)
        {
            children.Add(peer);
        }

        return children;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override string GetLocalizedControlTypeCore() => "date picker";
}
