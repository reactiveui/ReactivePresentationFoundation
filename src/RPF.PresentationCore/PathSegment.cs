// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents PathSegment path data.</summary>
public abstract class PathSegment : Animatable
{
    /// <summary>Identifies the IsStroked dependency property.</summary>
    public static readonly DependencyProperty IsStrokedProperty = DependencyProperty.Register(
        nameof(IsStroked),
        typeof(bool),
        typeof(PathSegment),
        new(true));

    /// <summary>Identifies the IsSmoothJoin dependency property.</summary>
    public static readonly DependencyProperty IsSmoothJoinProperty = DependencyProperty.Register(
        nameof(IsSmoothJoin),
        typeof(bool),
        typeof(PathSegment),
        new(false));

    /// <summary>Initializes a new instance of the <see cref="PathSegment"/> class.</summary>
    internal PathSegment()
    {
    }

    /// <summary>Gets or sets the IsStroked value.</summary>
    public bool IsStroked
    {
        get => (bool)GetValue(IsStrokedProperty)!;
        set => SetValue(IsStrokedProperty, value);
    }

    /// <summary>Gets or sets the IsSmoothJoin value.</summary>
    public bool IsSmoothJoin
    {
        get => (bool)GetValue(IsSmoothJoinProperty)!;
        set => SetValue(IsSmoothJoinProperty, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new PathSegment Clone() => (PathSegment)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new PathSegment CloneCurrentValue() => (PathSegment)base.CloneCurrentValue();
}
