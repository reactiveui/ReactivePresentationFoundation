// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Controls;

/// <summary>Provides native items-host designation independently of generated collection ownership.</summary>
public abstract partial class Panel
{
    /// <summary>Identifies whether this panel is designated to present generated items.</summary>
    public static readonly DependencyProperty IsItemsHostProperty = DependencyProperty.Register(
        nameof(IsItemsHost),
        typeof(bool),
        typeof(Panel),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.NotDataBindable, OnIsItemsHostChanged));

    /// <summary>The native rejection for explicit markup on a designated host.</summary>
    private const string ExplicitItemsHostChildrenMessage =
        "Cannot explicitly modify Children collection of Panel used as ItemsPanel for ItemsControl. ItemsControl generates child elements for Panel.";

    /// <summary>The native rejection for a designated host without an items owner.</summary>
    private const string MissingItemsHostOwnerMessage =
        "A panel with IsItemsHost=\"true\" is not nested in an ItemsControl. Panel must be nested in ItemsControl to get and show items.";

    /// <summary>Gets or sets whether the panel is designated to present generated items.</summary>
    [Bindable(false)]
    [Category("Behavior")]
    public bool IsItemsHost
    {
        get => (bool)GetValue(IsItemsHostProperty)!;
        set => SetValue(IsItemsHostProperty, value);
    }

    /// <summary>Receives effective changes to items-host designation.</summary>
    /// <param name="oldIsItemsHost">The previous designation.</param>
    /// <param name="newIsItemsHost">The accepted designation.</param>
    protected virtual void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
    }

    /// <summary>Forwards the accepted property transition to the ordinary virtual hook.</summary>
    /// <param name="target">The changed panel.</param>
    /// <param name="args">The accepted transition.</param>
    private static void OnIsItemsHostChanged(DependencyObject target, DependencyPropertyChangedEventArgs args) =>
        ((Panel)target).OnIsItemsHostChanged((bool)args.OldValue!, (bool)args.NewValue!);

    /// <summary>Rejects standalone designation before creating or returning the authoritative collection.</summary>
    private void VerifyItemsHostOwner()
    {
        if (!IsItemsHost || TemplatedParent is ItemsControl)
        {
            return;
        }

        throw new InvalidOperationException(MissingItemsHostOwnerMessage);
    }
}
