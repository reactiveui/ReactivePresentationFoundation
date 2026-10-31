// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Owns a dependency property registered through the public WPF registration API.</summary>
public sealed class SmokeOwner : DependencyObject
{
    /// <summary>Identifies the <see cref="Count"/> dependency property.</summary>
    public static readonly DependencyProperty CountProperty =
        DependencyProperty.Register(nameof(Count), typeof(int), typeof(SmokeOwner), new(0));

    /// <summary>Gets or sets the registered count.</summary>
    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }
}
