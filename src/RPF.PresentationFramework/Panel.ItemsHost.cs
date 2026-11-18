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

    /// <summary>Retains the actual composed generator's owning control independently of visual placement.</summary>
    private ItemsControl? _generatedItemsOwner;

    /// <summary>Retains generator connection independently of collection factory success.</summary>
    private bool _generatorConnected;

    /// <summary>Holds back the layout invalidation of visual child changes while containers are attached for preparation.</summary>
    private bool _holdsVisualChildrenLayout;

    /// <summary>Retains that a visual child change was held back.</summary>
    private bool _heldVisualChildrenLayout;

    /// <summary>Gets or sets whether the panel is designated to present generated items.</summary>
    [Bindable(false)]
    [Category("Behavior")]
    public bool IsItemsHost
    {
        get => (bool)GetValue(IsItemsHostProperty)!;
        set => SetValue(IsItemsHostProperty, value);
    }

    /// <summary>Gets the owning control registered by an actual container coordinator.</summary>
    internal ItemsControl? GeneratedItemsOwner => _generatedItemsOwner;

    /// <summary>Gets whether public writes are restricted by an actual connected generator.</summary>
    internal bool IsDataBound => IsItemsHost && _generatorConnected;

    /// <summary>Holds back the layout invalidation of visual child changes until <see cref="ReleaseVisualChildrenLayout"/> is called.</summary>
    internal void HoldVisualChildrenLayout() => _holdsVisualChildrenLayout = true;

    /// <summary>Ends the hold on the layout invalidation of visual child changes.</summary>
    /// <param name="publish">Whether the held changes stay, so that the invalidation is made, or are discarded because they were undone.</param>
    internal void ReleaseVisualChildrenLayout(bool publish)
    {
        var held = _heldVisualChildrenLayout;
        _holdsVisualChildrenLayout = false;
        _heldVisualChildrenLayout = false;
        if (!publish || !held)
        {
            return;
        }

        InvalidateMeasureForLayoutChange();
    }

    /// <summary>Called by the container coordinator before it changes the generated children, so that a panel that moves generated children elsewhere can take them back.</summary>
    internal virtual void OnGeneratedItemsChanging()
    {
    }

    /// <summary>Registers the actual composed generator owner without inferring arbitrary visual ancestry.</summary>
    /// <param name="owner">The owning control, or null when the generator retires.</param>
    internal void RegisterGeneratedItemsHost(ItemsControl? owner)
    {
        VerifyAccess();
        if (ReferenceEquals(_generatedItemsOwner, owner))
        {
            return;
        }

        if (owner is null)
        {
            IsItemsHost = false;
            _generatedItemsOwner = null;
            return;
        }

        _generatedItemsOwner = owner;
        IsItemsHost = true;
    }

    /// <inheritdoc/>
    internal override void OnVisualChildrenLayoutChanged()
    {
        if (_holdsVisualChildrenLayout)
        {
            _heldVisualChildrenLayout = true;
            return;
        }

        base.OnVisualChildrenLayoutChanged();
    }

    /// <summary>Receives effective changes to items-host designation.</summary>
    /// <param name="oldIsItemsHost">The previous designation.</param>
    /// <param name="newIsItemsHost">The accepted designation.</param>
    protected virtual void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        if (_generatedItemsOwner is null)
        {
            return;
        }

        if (!newIsItemsHost)
        {
            _generatorConnected = false;
        }

        _children?.ClearInternal();
    }

    /// <summary>Forwards the accepted property transition to the ordinary virtual hook.</summary>
    /// <param name="target">The changed panel.</param>
    /// <param name="args">The accepted transition.</param>
    private static void OnIsItemsHostChanged(DependencyObject target, DependencyPropertyChangedEventArgs args) =>
        ((Panel)target).OnIsItemsHostChanged((bool)args.OldValue!, (bool)args.NewValue!);

    /// <summary>Rejects standalone designation before creating or returning the authoritative collection.</summary>
    private void VerifyItemsHostOwner()
    {
        if (!IsItemsHost || ItemsControl.GetItemsOwner(this) is not null)
        {
            return;
        }

        throw new InvalidOperationException(MissingItemsHostOwnerMessage);
    }

    /// <summary>Connects a composed generator before invoking its virtual collection factory.</summary>
    /// <returns>The actual generated collection, including a retained null after factory failure.</returns>
    private UIElementCollection? GetGeneratedItemsChildren()
    {
        if (_generatorConnected)
        {
            return _children;
        }

        _generatorConnected = true;
        if (_children is null || _children.LogicalParent is not null)
        {
            _children?.ClearInternal();
            _children = CreateUIElementCollection(null);
        }

        return _children;
    }
}
