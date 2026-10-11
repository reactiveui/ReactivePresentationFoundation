// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Declares dependency properties and a default property for component-model trim tests.</summary>
[DefaultProperty(nameof(Count))]
public sealed class AotTrimDescriptorOwner : DependencyObject
{
    /// <summary>Identifies the Count dependency property.</summary>
    public static readonly DependencyProperty CountProperty =
        DependencyProperty.Register(nameof(Count), typeof(int), typeof(AotTrimDescriptorOwner), new(0));

    /// <summary>Identifies the Label dependency property.</summary>
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(AotTrimDescriptorOwner), new(string.Empty));

    /// <summary>Gets or sets the count.</summary>
    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }

    /// <summary>Gets or sets the label.</summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }
}
