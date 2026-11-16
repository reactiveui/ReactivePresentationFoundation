// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

/// <summary>Groups shareable models without imposing visual-tree ownership.</summary>
[ContentProperty("Children")]
public sealed class Model3DGroup : Model3D
{
    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(Model3DCollection),
        typeof(Model3DGroup),
        new(CreateEmptyChildren()));

    /// <summary>Retains the weak default-collection promotion subscription.</summary>
    private EventHandler? _defaultChildrenChanged;

    /// <summary>Retains the per-owner mutable default collection until promotion.</summary>
    private Model3DCollection? _defaultChildren;

    /// <summary>Initializes a new instance of the <see cref="Model3DGroup"/> class.</summary>
    public Model3DGroup() => _ = Children;

    /// <summary>Gets or sets the Children value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF contract exposes a replaceable collection dependency property.")]
    public Model3DCollection Children
    {
        get => (Model3DCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Model3DGroup Clone() => (Model3DGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Model3DGroup CloneCurrentValue() => (Model3DGroup)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect3D GetBoundsCore()
    {
        var result = Rect3D.Empty;
        if (Children is not { } children)
        {
            return result;
        }

        foreach (var child in children)
        {
            result.Union(child.Bounds);
        }

        return result;
    }

    /// <inheritdoc/>
    protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
    {
        if (!ReferenceEquals(dependencyProperty, ChildrenProperty))
        {
            return base.ResolveFallbackValue(dependencyProperty);
        }

        if (_defaultChildren is null)
        {
            _defaultChildren = new();
            OnFreezablePropertyChanged(null, _defaultChildren);
            _defaultChildrenChanged = DefaultCollectionPromotion.Listen(
                this,
                _defaultChildren,
                static (owner, child) => ((Model3DGroup)owner).PromoteChildren(child));
        }

        return _defaultChildren;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!ReferenceEquals(e.Property, ChildrenProperty) || _defaultChildren is null || ReferenceEquals(e.NewValue, _defaultChildren))
        {
            return;
        }

        DefaultCollectionPromotion.Remove(_defaultChildren, _defaultChildrenChanged);
        _defaultChildrenChanged = null;
        OnFreezablePropertyChanged(_defaultChildren, null);
        _defaultChildren = null;
    }

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        var source = (Model3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren(originalChildren.Clone());
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        var source = (Model3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren(originalChildren.CloneCurrentValue());
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        var source = (Model3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren((Model3DCollection)originalChildren.GetAsFrozen());
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        var source = (Model3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren((Model3DCollection)originalChildren.GetCurrentValueAsFrozen());
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Model3DGroup();

    /// <summary>Creates the shared frozen empty metadata collection.</summary>
    /// <returns>The computed value.</returns>
    private static Model3DCollection CreateEmptyChildren()
    {
        var value = new Model3DCollection();
        value.Freeze();
        return value;
    }

    /// <summary>Promotes the edited owner-specific default collection to a local value.</summary>
    /// <param name="child">The edited default collection.</param>
    private void PromoteChildren(Freezable child)
    {
        if (!ReferenceEquals(_defaultChildren, child))
        {
            return;
        }

        SetValue(ChildrenProperty, child);
        DefaultCollectionPromotion.Remove(child, _defaultChildrenChanged);
        _defaultChildrenChanged = null;
        OnFreezablePropertyChanged(_defaultChildren, null);
        _defaultChildren = null;
    }

    /// <summary>Replaces the tracked default graph edge and its weak promotion subscription.</summary>
    /// <param name="copy">The copy value.</param>
    private void ReplaceDefaultChildren(Model3DCollection copy)
    {
        DefaultCollectionPromotion.Remove(_defaultChildren, _defaultChildrenChanged);
        OnFreezablePropertyChanged(_defaultChildren, copy);
        _defaultChildren = copy;
        _defaultChildrenChanged = DefaultCollectionPromotion.Listen(
            this,
            copy,
            static (owner, child) => ((Model3DGroup)owner).PromoteChildren(child));
        _ = GetValue(ChildrenProperty);
    }
}
