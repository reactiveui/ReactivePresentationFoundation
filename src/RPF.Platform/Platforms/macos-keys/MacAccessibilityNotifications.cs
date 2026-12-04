// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>Decides which <c>NSAccessibility</c> notifications a change of a node calls for.</summary>
internal static class MacAccessibilityNotifications
{
    /// <summary>The states that a check box or radio button shows as its value.</summary>
    private const AccessibleStates CheckStates = AccessibleStates.Checked | AccessibleStates.Indeterminate;

    /// <summary>Works out the notifications for what a refresh found different.</summary>
    /// <param name="changes">What changed.</param>
    /// <param name="newStates">The state set after the refresh.</param>
    /// <returns>The notifications; the caller posts them in the order of <see cref="MacNotification"/>.</returns>
    internal static MacNotificationSet For(in AccessibleChangeSet changes, AccessibleStates newStates)
    {
        var kinds = changes.Kinds;
        var set = MacNotificationSet.Empty;
        set = (kinds & AccessibleChangeKinds.Name) != 0 ? set.With(MacNotification.TitleChanged) : set;
        set = (kinds & AccessibleChangeKinds.Role) != 0 ? set.With(MacNotification.LayoutChanged) : set;
        set = (kinds & AccessibleChangeKinds.Bounds) != 0 ? set.With(MacNotification.Moved).With(MacNotification.Resized) : set;
        set = (kinds & (AccessibleChangeKinds.Value | AccessibleChangeKinds.Text)) != 0 ? set.With(MacNotification.ValueChanged) : set;
        set = (kinds & (AccessibleChangeKinds.Caret | AccessibleChangeKinds.Selection)) != 0 ? set.With(MacNotification.SelectedTextChanged) : set;
        return (kinds & AccessibleChangeKinds.States) != 0 ? WithStates(set, changes.OldStates, newStates) : set;
    }

    /// <summary>Adds the notifications that follow from a change of the state set.</summary>
    /// <param name="set">The notifications so far.</param>
    /// <param name="before">The earlier states.</param>
    /// <param name="after">The later states.</param>
    /// <returns>The notifications with those of the states.</returns>
    private static MacNotificationSet WithStates(MacNotificationSet set, AccessibleStates before, AccessibleStates after)
    {
        var difference = before ^ after;
        set = (difference & CheckStates) != 0 ? set.With(MacNotification.ValueChanged) : set;
        set = (difference & AccessibleStates.Selected) != 0 ? set.With(MacNotification.SelectedChildrenChanged) : set;
        if ((difference & AccessibleStates.Expanded) == 0)
        {
            return set;
        }

        return set.With((after & AccessibleStates.Expanded) != 0 ? MacNotification.RowExpanded : MacNotification.RowCollapsed);
    }
}
