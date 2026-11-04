// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Controls inherited property and resource lookup at framework tree boundaries.</summary>
public partial class FrameworkElement
{
    /// <summary>Stores the element's resource and inherited-property boundary.</summary>
    private InheritanceBehavior _inheritanceBehavior;

    /// <summary>Requests retained-edge capture from the ordinary context walk's admitted child snapshot.</summary>
    private bool _captureBoundaryChildren;

    /// <summary>Gets or sets the inheritance and resource lookup behavior for this element.</summary>
    protected internal InheritanceBehavior InheritanceBehavior
    {
        get => _inheritanceBehavior;
        set => SetInheritanceBehavior(value);
    }

    // Preserve the native API nullable metadata context for these internal boundary overrides.
#nullable disable annotations
    /// <inheritdoc/>
    internal override InheritanceBoundaryFlags CaptureInheritanceBoundary(DependencyObject parent) => InheritanceBoundary.Capture(this, parent);

    /// <inheritdoc/>
    internal override bool AllowsCapturedInheritanceBoundary(DependencyProperty property, Type parentType, InheritanceBoundaryFlags boundary) =>
        InheritanceBoundary.Allows(this, parentType, property, boundary);

    /// <inheritdoc/>
    internal override bool RetainsInheritedBoundaryValueWithoutParent(DependencyProperty property) =>
        InheritanceBoundary.SkipNext(_inheritanceBehavior) &&
        property.GetMetadata(GetType()) is not FrameworkPropertyMetadata { OverridesInheritanceBehavior: true };

#nullable restore annotations

    /// <summary>Validates and changes the boundary before initialization finishes.</summary>
    /// <param name="value">The requested lookup behavior.</param>
    private void SetInheritanceBehavior(InheritanceBehavior value)
    {
        if (IsInitialized)
        {
            throw new InvalidOperationException("InheritanceBehavior cannot be set after initialization.");
        }

        if ((uint)value > (uint)InheritanceBehavior.SkipAllNext)
        {
            throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(InheritanceBehavior));
        }

        var attached = GetInheritanceParent() is not null;
        var captureChildren = attached && !InheritanceBoundary.SkipNow(_inheritanceBehavior) && InheritanceBoundary.SkipNow(value);
        if (attached && _inheritanceBehavior != value)
        {
            CaptureInheritedBoundaryValues();
        }

        _inheritanceBehavior = value;
        if (!attached)
        {
            return;
        }

        _captureBoundaryChildren |= captureChildren;
        RefreshContextInheritance();
        SynchronizeInheritedParentRoute();
    }

    /// <summary>Preserves only child edges established before this initialization boundary changes.</summary>
    /// <param name="children">The ordinary context walk's already admitted child routes.</param>
    private void CaptureExistingBoundaryChildren(ref ContextChildSnapshot children)
    {
        if (!_captureBoundaryChildren)
        {
            return;
        }

        _captureBoundaryChildren = false;
        if (!InheritanceBoundary.SkipNow(_inheritanceBehavior))
        {
            return;
        }

        for (var index = 0; index < children.Count; index++)
        {
            var entry = children.GetEntry(index);
            if (IsContextChildCurrent(entry))
            {
                entry.Element.CaptureRetainedChildBoundary(this);
            }
        }
    }
}
