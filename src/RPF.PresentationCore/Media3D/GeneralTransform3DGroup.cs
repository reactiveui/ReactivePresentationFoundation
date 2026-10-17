// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable

namespace System.Windows.Media.Media3D;

/// <summary>Composes child transforms in collection order.</summary>
[System.Windows.Markup.ContentProperty(nameof(Children))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class GeneralTransform3DGroup : GeneralTransform3D
{
    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(GeneralTransform3DCollection),
        typeof(GeneralTransform3DGroup),
        PropertyMetadata.CreateFreezableDefault(CreateEmptyChildren()));

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform3DGroup"/> class.</summary>
    public GeneralTransform3DGroup() => _ = Children;

    /// <summary>Gets or sets the Children value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF contract exposes a replaceable collection dependency property.")]
    public GeneralTransform3DCollection Children
    {
        get => (GeneralTransform3DCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <inheritdoc/>
    public override GeneralTransform3D Inverse
    {
        get
        {
            var children = Children;
            return children is null || children.Count == 0 ? null : CreateInverse(children);
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeneralTransform3DGroup Clone() => (GeneralTransform3DGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeneralTransform3DGroup CloneCurrentValue() => (GeneralTransform3DGroup)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override bool TryTransform(Point3D inPoint, out Point3D result)
    {
        result = inPoint;
        var children = Children;
        if (children is null || children.Count == 0)
        {
            return false;
        }

        for (int index = 0, count = children.Count; index < count; index++)
        {
            if (!children[index].TryTransform(inPoint, out result))
            {
                return false;
            }

            inPoint = result;
        }

        return true;
    }

    /// <inheritdoc/>
    public override Rect3D TransformBounds(Rect3D rect)
    {
        var children = Children;
        if (children is null)
        {
            return rect;
        }

        for (int index = 0, count = children.Count; index < count; index++)
        {
            rect = children[index].TransformBounds(rect);
        }

        return rect;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeneralTransform3DGroup();

    /// <summary>Creates the shared frozen empty metadata collection.</summary>
    /// <returns>The computed value.</returns>
    private static GeneralTransform3DCollection CreateEmptyChildren()
    {
        var value = new GeneralTransform3DCollection();
        value.Freeze();
        return value;
    }

    /// <summary>Composes child inverses in reverse collection order.</summary>
    /// <param name="children">The nonempty child collection.</param>
    /// <returns>The inverse group, or null when a child has no inverse.</returns>
    private static GeneralTransform3DGroup CreateInverse(GeneralTransform3DCollection children)
    {
        var group = new GeneralTransform3DGroup();
        for (var index = children.Count - 1; index >= 0; index--)
        {
            var inverse = children[index].Inverse;
            if (inverse is null)
            {
                return null;
            }

            group.Children.Add(inverse);
        }

        return group;
    }
}
