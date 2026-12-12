// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Owns a dependency property used only by the reflection-switch tests, so no other test caches its type description.</summary>
public sealed class ReflectionSwitchOwner : DependencyObject
{
    /// <summary>Identifies the Count dependency property.</summary>
    public static readonly DependencyProperty CountProperty =
        DependencyProperty.Register(nameof(Count), typeof(int), typeof(ReflectionSwitchOwner), new(0));

    /// <summary>Gets or sets the count.</summary>
    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }
}
