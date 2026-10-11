// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A dependency object with a dependency property that has a default value and an attached property.</summary>
public sealed class SaveElement : DependencyObject
{
    /// <summary>Identifies <see cref="Size"/>.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(nameof(Size), typeof(double), typeof(SaveElement), new(1.0));

    /// <summary>Identifies the attached Rank property.</summary>
    public static readonly DependencyProperty RankProperty =
        DependencyProperty.RegisterAttached("Rank", typeof(int), typeof(SaveElement), new(0));

    /// <summary>Gets or sets the size.</summary>
    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets the attached rank of an object.</summary>
    /// <param name="element">The object.</param>
    /// <returns>The rank.</returns>
    public static int GetRank(DependencyObject element) => (int)element.GetValue(RankProperty);

    /// <summary>Sets the attached rank of an object.</summary>
    /// <param name="element">The object.</param>
    /// <param name="value">The rank.</param>
    public static void SetRank(DependencyObject element, int value) => element.SetValue(RankProperty, value);
}
