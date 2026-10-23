// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Combines an ordered collection of transformations into one transformation.</summary>
public sealed class TransformGroup : Transform
{
    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(TransformCollection),
        typeof(TransformGroup),
        new(null));

    /// <summary>Initializes a new instance of the <see cref="TransformGroup"/> class with no children.</summary>
    public TransformGroup() => Children = new();

    /// <summary>Gets or sets the transformations applied in order.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "Retains the pinned WPF TransformGroup property type.")]
    public TransformCollection Children { get => (TransformCollection)GetValue(ChildrenProperty)!; set => SetValue(ChildrenProperty, value); }

    /// <summary>Gets the matrix that represents the product of the child transformations in order.</summary>
    public override Matrix Value
    {
        get
        {
            var matrix = Matrix.Identity;
            foreach (var child in Children)
            {
                matrix = Matrix.Multiply(matrix, child.Value);
            }

            return matrix;
        }
    }

    /// <inheritdoc/>
    internal override bool IsIdentity => ChildrenAreIdentity(Children);

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new TransformGroup Clone() => (TransformGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new TransformGroup CloneCurrentValue() => (TransformGroup)base.CloneCurrentValue();

    /// <summary>Creates a new empty instance of this transformation.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new TransformGroup();

    /// <summary>Checks each child's canonical identity without multiplying matrices.</summary>
    /// <param name="children">The possibly absent child collection.</param>
    /// <returns>Whether every child is identity.</returns>
    private static bool ChildrenAreIdentity(TransformCollection? children)
    {
        if (children is null)
        {
            return true;
        }

        foreach (var child in children)
        {
            if (!child.IsIdentity)
            {
                return false;
            }
        }

        return true;
    }
}
