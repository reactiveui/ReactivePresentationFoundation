// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Parent constraint ordering adapted from dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows;

/// <summary>Supplies the native enabled event and forced parent constraint.</summary>
public partial class UIElement
{
    /// <summary>Gets the callback-free enabled generations and pending operation.</summary>
    internal EnabledConstraintState EnabledConstraintState { get; } = new();

    /// <summary>Captures the framework-owned enabled ancestry.</summary>
    /// <returns>A callback-free ownership predicate.</returns>
    internal virtual Func<bool> CaptureEnabledOwnership() => CaptureEnabledVisualOwnership();

    /// <summary>Captures framework-owned enabled child routes.</summary>
    /// <param name="children">Receives captured child routes.</param>
    /// <param name="sourceCurrent">Checks whether the source transition remains current.</param>
    internal virtual void CaptureEnabledChildren(List<EnabledConstraintRoute> children, Func<bool> sourceCurrent) =>
        CaptureEnabledVisualChildren(children, sourceCurrent);

    /// <inheritdoc/>
    internal override void InvalidateInheritedValueRequest(DependencyProperty property)
    {
        base.InvalidateInheritedValueRequest(property);
        if (!ReferenceEquals(property, IsEnabledProperty))
        {
            return;
        }

        EnabledConstraintState.Request();
    }

    /// <inheritdoc/>
    internal override void OnPropertyStorageAccepted(object storage, object? previous, object? current)
    {
        base.OnPropertyStorageAccepted(storage, previous, current);
        if (!ReferenceEquals(storage, IsEnabledProperty.Storage))
        {
            return;
        }

        EnabledConstraintState.Accept();
    }

    /// <summary>Composes the requested enabled value with the native parent and core contributions.</summary>
    /// <param name="owner">The input element being coerced.</param>
    /// <param name="value">The requested enabled value.</param>
    /// <returns>The effective enabled constraint.</returns>
    private static bool CoerceEnabledConstraint(DependencyObject owner, object value)
    {
        var element = (UIElement)owner;
        if (value is not true)
        {
            return false;
        }

        DependencyObject? parent = element.GetUIParentCore() as ContentElement;
        if (parent is null)
        {
            for (var visual = element.InputParentVisual; visual is not null; visual = visual.InputParentVisual)
            {
                if (visual is UIElement)
                {
                    parent = visual;
                    break;
                }
            }
        }

        return (parent is null || parent.GetValue(IsEnabledProperty) is true) && element.IsEnabledCore;
    }

    /// <summary>Publishes the native event, descendant coercions and committed input maintenance.</summary>
    /// <param name="args">The effective enabled property change.</param>
    private void OnEnabledConstraintChanged(DependencyPropertyChangedEventArgs args) =>
        EnabledConstraint.Notify(this, () => _isEnabledChangedHandlers?.Invoke(this, args), UpdateEnabled);
}
