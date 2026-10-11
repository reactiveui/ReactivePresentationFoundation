// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Scopes joint ownership dispatch to the exact protected child callback.</summary>
public partial class Visual
{
    /// <summary>Distinguishes a nested ordinary callback from an outer joint callback without retaining completed trees.</summary>
    [ThreadStatic]
    private static ParentNotificationFrame _parentNotification;

    /// <summary>Claims only a matching joint base call, before any lower-level callback can reenter.</summary>
    /// <param name="current">Whether the claimed physical transition remains current.</param>
    /// <returns>Whether this call belongs to a joint dispatch, including stale or repeated base calls.</returns>
    internal bool TryClaimJointParentNotification(out bool current)
    {
        ref var frame = ref _parentNotification;
        if (!ReferenceEquals(frame.Child, this) || !frame.Joint)
        {
            current = false;
            return false;
        }

        current = !frame.Claimed && _parentChangeVersion == frame.Version && ReferenceEquals(ParentVisual, frame.Parent);
        frame.Claimed = true;
        return true;
    }

    /// <summary>Restores the outer frame before parent collection and initialization notifications.</summary>
    /// <param name="parent">The captured physical parent.</param>
    /// <param name="oldParent">The captured previous physical parent.</param>
    /// <param name="version">The captured physical revision.</param>
    /// <param name="joint">Whether logical context has a separate publisher.</param>
    private void DispatchParentNotification(Visual? parent, DependencyObject? oldParent, ulong version, bool joint)
    {
        var previous = _parentNotification;
        _parentNotification = new() { Child = this, Parent = parent, Version = version, Joint = joint };
        try
        {
            OnVisualParentChanged(oldParent);
        }
        finally
        {
            _parentNotification = previous;
        }
    }

    /// <summary>Holds only synchronous callback authority and is cleared when the outermost dispatch returns.</summary>
    private struct ParentNotificationFrame
    {
        /// <summary>Gets or sets the exact callback receiver.</summary>
        internal Visual? Child { readonly get; set; }

        /// <summary>Gets or sets the committed physical parent.</summary>
        internal Visual? Parent { readonly get; set; }

        /// <summary>Gets or sets the captured physical revision.</summary>
        internal ulong Version { readonly get; set; }

        /// <summary>Gets or sets whether logical work is published separately.</summary>
        internal bool Joint { readonly get; set; }

        /// <summary>Gets or sets whether a matching base call already claimed the lower phases.</summary>
        internal bool Claimed { readonly get; set; }
    }
}
