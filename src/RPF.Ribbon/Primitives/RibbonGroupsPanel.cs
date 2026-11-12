// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the ribbon groups panel.</summary>
public class RibbonGroupsPanel : StackPanel, ISupportStarLayout
{
    /// <summary>Identifies the is star layout pass dependency property.</summary>
    public static readonly DependencyProperty IsStarLayoutPassProperty;

    /// <summary>Stores the key that writes the is star layout pass dependency property.</summary>
    private static readonly DependencyPropertyKey IsStarLayoutPassPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsStarLayoutPass), typeof(bool), typeof(RibbonGroupsPanel), new(default(bool)));

    /// <summary>Initializes static members of the <see cref="RibbonGroupsPanel"/> class.</summary>
    static RibbonGroupsPanel()
    {
        IsStarLayoutPassProperty = IsStarLayoutPassPropertyKey.DependencyProperty;
    }

    /// <summary>Gets a value indicating whether is star layout pass applies.</summary>
    public bool IsStarLayoutPass
    {
        get => (bool)GetValue(IsStarLayoutPassProperty);
    }

    /// <summary>Performs the register star layout provider operation.</summary>
    /// <param name="starLayoutInfoProvider">The star layout info provider.</param>
    public void RegisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider) =>
        throw new NotSupportedException("RibbonGroupsPanel.RegisterStarLayoutProvider is not implemented by RPF yet.");

    /// <summary>Performs the unregister star layout provider operation.</summary>
    /// <param name="starLayoutInfoProvider">The star layout info provider.</param>
    public void UnregisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider) =>
        throw new NotSupportedException("RibbonGroupsPanel.UnregisterStarLayoutProvider is not implemented by RPF yet.");
}
