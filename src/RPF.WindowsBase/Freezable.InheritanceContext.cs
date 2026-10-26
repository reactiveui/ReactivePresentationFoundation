// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Tracks publication authority through binding-mentor ownership changes.</summary>
public abstract partial class Freezable
{
    /// <summary>Tracks inherited identities without retaining a mentor or subscription to it.</summary>
    private readonly Dictionary<DependencyProperty, (ulong RequestVersion, ulong SourceVersion)> _contextRequests = [];

    /// <summary>Invalidates requests captured before an ancestry transition.</summary>
    private ulong _contextVersion;

    /// <inheritdoc/>
    internal override bool HasMultipleInheritanceContexts => _hasMultipleInheritanceContexts;

    /// <inheritdoc/>
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty? property) => AddOwner(context, property);

    /// <inheritdoc/>
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty? property) => RemoveOwner(context, property);

    /// <inheritdoc/>
    internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) BeginInheritedValueUpdate(DependencyProperty property)
    {
        var revision = _contextRequests.GetValueOrDefault(property);
        revision.RequestVersion = unchecked(revision.RequestVersion + 1);
        _contextRequests[property] = revision;
        return (_contextVersion, revision.RequestVersion, revision.SourceVersion);
    }

    /// <inheritdoc/>
    internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) ReadInheritedValueContext(DependencyProperty property)
    {
        var revision = _contextRequests.GetValueOrDefault(property);
        return (_contextVersion, revision.RequestVersion, revision.SourceVersion);
    }

    /// <inheritdoc/>
    internal override void InvalidateInheritedValueRequest(DependencyProperty property)
    {
        if (!property.GetMetadata(GetType()).IsInherited)
        {
            return;
        }

        var revision = _contextRequests.GetValueOrDefault(property);
        revision.SourceVersion = unchecked(revision.SourceVersion + 1);
        _contextRequests[property] = revision;
    }

    /// <summary>Invalidates captured requests without turning a binding mentor into a property inheritance parent.</summary>
    /// <param name="sender">The object whose mentor chain changed.</param>
    /// <param name="args">The change arguments.</param>
    private void RefreshContextInheritedValues(object? sender, EventArgs args) =>
        _contextVersion = unchecked(_contextVersion + 1);
}
