// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Owns dependency properties registered through the public WPF registration API.</summary>
public sealed class SmokeOwner : DependencyObject
{
    /// <summary>Identifies the <see cref="Count"/> dependency property.</summary>
    public static readonly DependencyProperty CountProperty =
        DependencyProperty.Register(nameof(Count), typeof(int), typeof(SmokeOwner), new(0));

    /// <summary>Identifies the <see cref="Bounded"/> dependency property, whose validation callback rejects values above nine.</summary>
    public static readonly DependencyProperty BoundedProperty =
        DependencyProperty.Register(
            nameof(Bounded),
            typeof(int),
            typeof(SmokeOwner),
            new(0),
            static value => value is int count && count <= BoundedLimit);

    /// <summary>Identifies the <see cref="OwnedTransform"/> dependency property.</summary>
    public static readonly DependencyProperty OwnedTransformProperty =
        DependencyProperty.Register(nameof(OwnedTransform), typeof(Transform), typeof(SmokeOwner), new((object?)null));

    /// <summary>The largest value the <see cref="Bounded"/> property accepts.</summary>
    private const int BoundedLimit = 9;

    /// <summary>Gets or sets the registered count.</summary>
    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }

    /// <summary>Gets or sets the bounded count, which the validation callback limits to nine.</summary>
    public int Bounded
    {
        get => (int)GetValue(BoundedProperty);
        set => SetValue(BoundedProperty, value);
    }

    /// <summary>Gets or sets the transform stored through the dependency property system.</summary>
    public Transform? OwnedTransform
    {
        get => (Transform?)GetValue(OwnedTransformProperty);
        set => SetValue(OwnedTransformProperty, value);
    }
}
