// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Adds actual logical membership before native visual enabled traversal.</summary>
public partial class FrameworkElement
{
    internal override Func<bool> CaptureEnabledOwnership()
    {
        var physical = base.CaptureEnabledOwnership();
        var parent = _logicalOwnership?.Parent;
        var version = LogicalOwnershipVersion;
        return () => physical() && IsEnabledLogicalOwnershipCurrent(parent, version);
    }

    /// <summary>Checks committed logical ownership without invoking application callbacks.</summary>
    /// <param name="parent">The captured logical owner.</param>
    /// <param name="version">The captured ownership revision.</param>
    /// <returns>Whether the captured ownership is still current.</returns>
    internal bool IsEnabledLogicalOwnershipCurrent(DependencyObject? parent, ulong version) =>
        LogicalOwnershipVersion == version && ReferenceEquals(_logicalOwnership?.Parent, parent);

    internal override void CaptureEnabledChildren(List<EnabledConstraintRoute> children, Func<bool> sourceCurrent)
    {
        EnabledLogicalChildren.Capture(this, LogicalChildren, children, sourceCurrent);
        if (!sourceCurrent())
        {
            return;
        }

        base.CaptureEnabledChildren(children, sourceCurrent);
    }

    /// <summary>Refreshes enabled constraints only while the committed logical and visual routes remain current.</summary>
    /// <param name="parent">The committed logical owner.</param>
    /// <param name="oldParent">The previous logical owner captured by this operation.</param>
    /// <param name="ownershipVersion">The captured logical ownership revision.</param>
    /// <param name="visualVersion">The captured visual parent revision.</param>
    private void RefreshEnabledLogicalParent(DependencyObject? parent, DependencyObject? oldParent, ulong ownershipVersion, ulong visualVersion)
    {
        bool IsCurrent() => IsEnabledLogicalOwnershipCurrent(parent, ownershipVersion) && ParentChangeVersion == visualVersion;
        var gateParent = parent as ContentElement ?? oldParent as ContentElement;
        if (!IsCurrent() || gateParent is null)
        {
            return;
        }

        var ownership = CaptureEnabledOwnership();
        var parentCurrent = gateParent.CaptureEnabledOwnership();
        bool RouteCurrent() => IsCurrent() && ownership() && parentCurrent();
        if (gateParent.GetValue(IsEnabledProperty) is not false || !RouteCurrent())
        {
            return;
        }

        _ = EnabledConstraint.Refresh(this, RouteCurrent);
    }
}
