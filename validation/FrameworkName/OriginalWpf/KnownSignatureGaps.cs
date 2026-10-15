// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace NameCompatibilityFixture;

/// <summary>Isolates pre-existing public signatures outside the Name-property feature scope.</summary>
public static class KnownSignatureGaps
{
    /// <summary>Requires WPF's SetterBaseCollection return type.</summary>
    /// <returns>The number of setters.</returns>
    public static int ProbeStyleSetters() => new Style(typeof(Border)).Setters.Count;

    /// <summary>Requires WPF's BindingBase parameter and BindingExpressionBase return type.</summary>
    /// <returns>Zero after the call.</returns>
    public static int ProbeSetBinding()
    {
        _ = new TextBlock().SetBinding(TextBlock.TextProperty, new Binding(nameof(FrameworkElement.Name)));
        return 0;
    }

    /// <summary>Requires WPF's integer-returning UIElementCollection.Add signature.</summary>
    /// <returns>The added child's index.</returns>
    public static int ProbeChildrenAdd() => new StackPanel().Children.Add(new Border());
}
