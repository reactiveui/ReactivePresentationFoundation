// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/MultiBindingExpression.cs.
namespace System.Windows.Data;

/// <content>Takes part in the edit transactions of a binding group.</content>
public sealed partial class MultiBindingExpression
{
    /// <summary>The child values the reverse converter produced for the group commit in progress, or null when none are pending.</summary>
    private object?[]? _groupValues;

    /// <summary>Gets whether a target edit waits for the group instead of writing the sources at once.</summary>
    private bool DefersToBindingGroup => BindingGroup is not null && ParentMultiBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default;

    /// <inheritdoc/>
    internal override void RefreshBindingGroupMembership()
    {
        if (IsDetached || HasExplicitBindingGroup || Target is not FrameworkElement element)
        {
            return;
        }

        var name = ParentMultiBinding.BindingGroupName;
        SetBindingGroup(string.IsNullOrEmpty(name) ? null : BindingExpression.FindNamedBindingGroup(element, name), false);
    }

    /// <summary>Gets the source objects that the children write to, so the group can run their edit transactions.</summary>
    /// <returns>The distinct source owners of the writable children.</returns>
    internal object[] GetGroupItems()
    {
        List<object> items = [];
        foreach (var child in _children)
        {
            if (child.WritesSource && child.GetSourceItem(null) is { } item && !items.Contains(item))
            {
                items.Add(item);
            }
        }

        return [.. items];
    }

    /// <summary>Runs the reverse converter for a pending target edit and keeps its result for the group commit.</summary>
    /// <returns>Always true: an edit the converter cannot split is dropped.</returns>
    internal bool PrepareGroupProposal()
    {
        _groupValues = null;
        if (IsDetached || !_isDirty || !WritesSource || _updatingSource || !EnsureChildren())
        {
            return true;
        }

        _updatingSource = true;
        try
        {
            _groupValues = ConvertProposedValue();
        }
        finally
        {
            _updatingSource = false;
        }

        return true;
    }

    /// <summary>Writes the child values that the group prepared and refreshes the target.</summary>
    /// <returns>Whether the writing succeeded or nothing was pending.</returns>
    internal bool UpdateSourceFromBindingGroup()
    {
        var values = _groupValues;
        _groupValues = null;
        if (values is null || IsDetached)
        {
            return true;
        }

        _ = WriteSourceValues(values);
        if (IsDetached)
        {
            return false;
        }

        _isDirty = false;
        if (_mode != BindingMode.TwoWay)
        {
            return true;
        }

        TransferTargetValue(true);
        return true;
    }
}
