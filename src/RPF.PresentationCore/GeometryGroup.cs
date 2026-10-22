// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Combines multiple geometries into one geometry.</summary>
[System.Windows.Markup.ContentProperty(nameof(Children))]
public sealed class GeometryGroup : Geometry
{
    /// <summary>Identifies the FillRule dependency property.</summary>
    public static readonly DependencyProperty FillRuleProperty = DependencyProperty.Register(
        nameof(FillRule),
        typeof(FillRule),
        typeof(GeometryGroup),
        new(FillRule.EvenOdd),
        static value => value is FillRule.EvenOdd or FillRule.Nonzero);

    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(GeometryCollection),
        typeof(GeometryGroup),
        PropertyMetadata.CreateFreezableDefault(CreateDefaultChildren()));

    /// <summary>Gets or sets the fill rule used to combine child figures.</summary>
    public FillRule FillRule
    {
        get => (FillRule)GetValue(FillRuleProperty)!;
        set => SetValue(FillRuleProperty, value);
    }

    /// <summary>Gets or sets the geometries in this group.</summary>
    public GeometryCollection Children
    {
        get => (GeometryCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <inheritdoc/>
    public override bool IsEmpty()
    {
        ReadPreamble();
        var children = Children;
        if (children is null)
        {
            return true;
        }

        for (var index = 0; index < children.Count; index++)
        {
            if (!children[index].IsEmpty())
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool MayHaveCurves()
    {
        ReadPreamble();
        if (Children is null)
        {
            return false;
        }

        foreach (var child in Children)
        {
            if (child.MayHaveCurves())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryGroup Clone() => (GeometryGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryGroup CloneCurrentValue() => (GeometryGroup)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeometryGroup();

    /// <summary>Creates the frozen prototype used for per-group default children.</summary>
    /// <returns>The immutable empty geometry collection.</returns>
    private static GeometryCollection CreateDefaultChildren()
    {
        var children = new GeometryCollection();
        children.Freeze();
        return children;
    }
}
