// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted in part from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/PriorityBindingExpression.cs.
namespace System.Windows.Data;

/// <content>Stores a priority binding as a raw local expression on a target that is not an element, resolving its children through the mentor.</content>
public sealed partial class PriorityBindingExpression
{
    /// <summary>Stores the accepted or provisional raw base of a nonvisual target.</summary>
    private object? _localBaseValue;

    /// <summary>Stores whether a transfer crossed the raw acceptance boundary.</summary>
    private bool _hasAcceptedLocalBase;

    /// <inheritdoc/>
    internal override bool UsesRawLocalStorage => Target is not FrameworkElement;

    /// <inheritdoc/>
    internal override bool UsesInitialPendingDefault => UsesRawLocalStorage;

    /// <inheritdoc/>
    internal override object? LocalBaseValue => _localBaseValue;

    /// <inheritdoc/>
    internal override bool HasAcceptedLocalBase => _hasAcceptedLocalBase;

    /// <summary>Rejects a child that writes its source without a source path, before an existing expression of the target is retired.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving property.</param>
    /// <param name="children">The sealed child definitions.</param>
    internal static void ValidateNonvisualChildren(DependencyObject target, DependencyProperty property, Binding[] children)
    {
        var twoWayDefault = property.GetMetadata(target.GetType()) is FrameworkPropertyMetadata { BindsTwoWayByDefault: true };
        for (var index = 0; index < children.Length; index++)
        {
            var mode = children[index].Mode;
            if (mode == BindingMode.Default)
            {
                mode = twoWayDefault ? BindingMode.TwoWay : BindingMode.OneWay;
            }

            if (mode is BindingMode.TwoWay or BindingMode.OneWayToSource && string.IsNullOrEmpty(children[index].Path?.Path))
            {
                throw new InvalidOperationException("A TwoWay binding requires a nonempty source path.");
            }
        }
    }

    /// <inheritdoc/>
    internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(TargetProperty, property);

    /// <inheritdoc/>
    internal override void PrepareLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = false;
    }

    /// <inheritdoc/>
    internal override void AcceptLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = true;
    }

    /// <inheritdoc/>
    internal override void ValidateLocalTarget()
    {
        if (TargetProperty is { } property && !property.ReadOnly && property.GetMetadata(Target.GetType()) is not FrameworkPropertyMetadata { IsDataBindingAllowed: false })
        {
            return;
        }

        throw new ArgumentException("The target dependency property does not permit data binding.", "dp");
    }

    /// <inheritdoc/>
    internal override void InitializeLocalSource() => RefreshExpression();

    /// <inheritdoc/>
    internal override void ReleaseOwnedResources() => ReleasePriorityResources();

    /// <inheritdoc/>
    internal override Expression CopyForFreezable(DependencyObject target, DependencyProperty property) =>
        new PriorityBindingExpression(target, property, ParentPriorityBinding, false, _definitions);

    /// <summary>Gets whether a child of this expression writes its source, so that edits of the target have to be observed.</summary>
    /// <returns>Whether at least one child accepts target edits.</returns>
    private bool AnyChildWritesSource()
    {
        for (var index = 0; index < _children.Length; index++)
        {
            if (_children[index].WritesSourceValue)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Starts or stops the observation of the focus of an element or content element target.</summary>
    /// <param name="subscribe">Whether to acquire the handler instead of retiring it.</param>
    private void SetLostFocusSubscription(bool subscribe)
    {
        if (Target is FrameworkElement element)
        {
            if (subscribe)
            {
                element.LostFocus += TargetLostFocus;
            }
            else
            {
                element.LostFocus -= TargetLostFocus;
            }
        }
        else if (Target is FrameworkContentElement content)
        {
            if (subscribe)
            {
                content.LostFocus += TargetLostFocus;
            }
            else
            {
                content.LostFocus -= TargetLostFocus;
            }
        }
    }
}
