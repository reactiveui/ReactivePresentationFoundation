// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Uses actual committed content ownership for enabled admission.</summary>
public partial class FrameworkContentElement
{
    internal override Func<bool> CaptureEnabledOwnership()
    {
        var parent = Parent;
        var version = _logicalParentVersion;
        return () => IsEnabledLogicalOwnershipCurrent(parent, version);
    }

    /// <summary>Checks committed logical ownership without invoking application callbacks.</summary>
    /// <param name="parent">The captured logical owner.</param>
    /// <param name="version">The captured ownership revision.</param>
    /// <returns>Whether the captured ownership is still current.</returns>
    internal bool IsEnabledLogicalOwnershipCurrent(DependencyObject? parent, ulong version) =>
        _logicalParentVersion == version && ReferenceEquals(Parent, parent);

    internal override void CaptureEnabledChildren(List<EnabledConstraintRoute> children, Func<bool> sourceCurrent) =>
        EnabledLogicalChildren.Capture(this, LogicalChildren, children, sourceCurrent);

    /// <summary>Applies the native new-parent, then old-parent false-only synchronization gate.</summary>
    /// <param name="change">The immutable logical transition being published.</param>
    private void RefreshEnabledLogicalParent((DependencyObject? OldParent, DependencyObject? Parent, ulong Version) change)
    {
        bool IsCurrent() => IsEnabledLogicalOwnershipCurrent(change.Parent, change.Version);
        if (!IsCurrent() || (change.Parent ?? change.OldParent) is not { } parent)
        {
            return;
        }

        // Native logical moves detach before attaching. Editing collections commit both edges
        // together, so retain the removed parent's accepted false gate across its own detachment.
        // Capture the transition's snapshot before the new parent's getter can reenter ownership.
        var previousParentDisabled = _previousEnabledParentDisabled;
        var parentCurrent = parent switch
        {
            UIElement element => element.CaptureEnabledOwnership(),
            ContentElement content => content.CaptureEnabledOwnership(),
            _ => null,
        };
        bool RouteCurrent() => IsCurrent() && (parentCurrent?.Invoke() ?? true);
        if ((parent.GetValue(IsEnabledProperty) is not false && !previousParentDisabled) || !RouteCurrent())
        {
            return;
        }

        _ = EnabledConstraint.Refresh(this, RouteCurrent);
    }
}
