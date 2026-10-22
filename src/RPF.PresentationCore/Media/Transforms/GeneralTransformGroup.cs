// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable

namespace System.Windows.Media;

/// <summary>Composes child transforms in collection order.</summary>
[System.Windows.Markup.ContentProperty(nameof(Children))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class GeneralTransformGroup : GeneralTransform
{
    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(GeneralTransformCollection),
        typeof(GeneralTransformGroup),
        PropertyMetadata.CreateFreezableDefault(CreateEmptyChildren()));

    /// <summary>Initializes a new instance of the <see cref="GeneralTransformGroup"/> class.</summary>
    public GeneralTransformGroup() => _ = Children;

    /// <summary>Gets or sets the Children value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF contract exposes a replaceable collection dependency property.")]
    public GeneralTransformCollection Children
    {
        get => (GeneralTransformCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <inheritdoc/>
    public override GeneralTransform Inverse
    {
        get
        {
            var children = Children;
            return children is null || children.Count == 0 ? null : CreateInverse(children);
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeneralTransformGroup Clone() => (GeneralTransformGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeneralTransformGroup CloneCurrentValue() => (GeneralTransformGroup)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override bool TryTransform(Point inPoint, out Point result)
    {
        result = inPoint;
        var children = Children;
        if (children is null || children.Count == 0)
        {
            return false;
        }

        var succeeded = true;
        for (var index = 0; index < children.Count; index++)
        {
            if (!children[index].TryTransform(inPoint, out result))
            {
                succeeded = false;
            }

            inPoint = result;
        }

        return succeeded;
    }

    /// <inheritdoc/>
    public override Rect TransformBounds(Rect rect)
    {
        var children = Children;
        if (children is null)
        {
            return rect;
        }

        for (var index = 0; index < children.Count; index++)
        {
            rect = children[index].TransformBounds(rect);
        }

        return rect;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeneralTransformGroup();

    /// <summary>Creates the shared frozen empty metadata collection.</summary>
    /// <returns>The computed value.</returns>
    private static GeneralTransformCollection CreateEmptyChildren()
    {
        var value = new GeneralTransformCollection();
        value.Freeze();
        return value;
    }

    /// <summary>Composes child inverses in reverse collection order.</summary>
    /// <param name="children">The nonempty child collection.</param>
    /// <returns>The inverse group, or null when a child has no inverse.</returns>
    private static GeneralTransformGroup CreateInverse(GeneralTransformCollection children)
    {
        var group = new GeneralTransformGroup();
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
