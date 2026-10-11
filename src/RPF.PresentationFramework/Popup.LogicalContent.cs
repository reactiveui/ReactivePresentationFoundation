// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Retains logical child ownership independently of the popup's transient visual surface.</summary>
public partial class Popup
{
    /// <summary>The actual logical membership retained across opening and closing.</summary>
    private UIElement? _logicalChild;

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => EnumerateLogicalChild();

    /// <summary>Validates logical admission before releasing the previous child's ownership.</summary>
    /// <param name="child">The requested child.</param>
    private void ValidateLogicalChild(UIElement? child)
    {
        if (child is FrameworkElement { Parent: { } parent } && !ReferenceEquals(parent, this))
        {
            throw new InvalidOperationException("A popup child must not belong to another logical tree.");
        }

        if (child is null)
        {
            return;
        }

        Visual.ValidateParentContextAttachment(this, child);
    }

    /// <summary>Changes logical ownership while retaining callback replacements as the current request.</summary>
    /// <param name="child">The requested logical membership.</param>
    private void UpdateLogicalChild(UIElement? child)
    {
        if (ReferenceEquals(_logicalChild, child))
        {
            return;
        }

        var previous = _logicalChild;
        _logicalChild = child;
        RemoveLogicalChild(previous);
        AddLogicalChildIfCurrent(child, () => ReferenceEquals(_logicalChild, child) && ReferenceEquals(Child, child));
    }

    /// <summary>Enumerates the retained child even while its independent surface is closed.</summary>
    /// <returns>The actual logical membership.</returns>
    private IEnumerator EnumerateLogicalChild()
    {
        if (_logicalChild is { } child)
        {
            yield return child;
        }
    }

    /// <summary>Checks whether a successful presentation or reentrant child replacement already owns the state.</summary>
    /// <param name="change">The failed property request.</param>
    /// <returns>Whether rollback would overwrite a committed result.</returns>
    private bool RetainsCommittedPresentation(DependencyPropertyChangedEventArgs change) =>
        (change.Property == IsOpenProperty && ((IsOpen && _window is not null) || (!IsOpen && _window is null))) ||
        (change.Property == ChildProperty && !ReferenceEquals(Child, change.NewValue));

    /// <summary>Restores the property and logical membership after a failed presentation request.</summary>
    /// <param name="change">The failed property request.</param>
    private void RollbackPresentationChange(DependencyPropertyChangedEventArgs change)
    {
        _rollingBack = true;
        try
        {
            SetCurrentValue(change.Property, change.OldValue);
            if (change.Property == ChildProperty)
            {
                UpdateLogicalChild(change.OldValue as UIElement);
            }
        }
        finally
        {
            _rollingBack = false;
        }
    }
}
