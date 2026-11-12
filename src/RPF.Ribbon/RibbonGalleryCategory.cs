// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon gallery category.</summary>
public class RibbonGalleryCategory : HeaderedItemsControl, IWeakEventListener
{
    /// <summary>Identifies the columns stretch to fill dependency property.</summary>
    public static readonly DependencyProperty ColumnsStretchToFillProperty = DependencyProperty.Register(nameof(ColumnsStretchToFill), typeof(bool), typeof(RibbonGalleryCategory));

    /// <summary>Identifies the header visibility dependency property.</summary>
    public static readonly DependencyProperty HeaderVisibilityProperty = DependencyProperty.Register(nameof(HeaderVisibility), typeof(Visibility), typeof(RibbonGalleryCategory));

    /// <summary>Identifies the is shared column size scope dependency property.</summary>
    public static readonly DependencyProperty IsSharedColumnSizeScopeProperty =
        DependencyProperty.Register(nameof(IsSharedColumnSizeScope), typeof(bool), typeof(RibbonGalleryCategory));

    /// <summary>Identifies the max column count dependency property.</summary>
    public static readonly DependencyProperty MaxColumnCountProperty = DependencyProperty.Register(nameof(MaxColumnCount), typeof(int), typeof(RibbonGalleryCategory));

    /// <summary>Identifies the min column count dependency property.</summary>
    public static readonly DependencyProperty MinColumnCountProperty = DependencyProperty.Register(nameof(MinColumnCount), typeof(int), typeof(RibbonGalleryCategory));

    /// <summary>Gets or sets a value indicating whether columns stretch to fill applies.</summary>
    public bool ColumnsStretchToFill
    {
        get => (bool)GetValue(ColumnsStretchToFillProperty);
        set => SetValue(ColumnsStretchToFillProperty, value);
    }

    /// <summary>Gets or sets the header visibility.</summary>
    public Visibility HeaderVisibility
    {
        get => (Visibility)GetValue(HeaderVisibilityProperty);
        set => SetValue(HeaderVisibilityProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is shared column size scope applies.</summary>
    public bool IsSharedColumnSizeScope
    {
        get => (bool)GetValue(IsSharedColumnSizeScopeProperty);
        set => SetValue(IsSharedColumnSizeScopeProperty, value);
    }

    /// <summary>Gets or sets the max column count.</summary>
    public int MaxColumnCount
    {
        get => (int)GetValue(MaxColumnCountProperty);
        set => SetValue(MaxColumnCountProperty, value);
    }

    /// <summary>Gets or sets the min column count.</summary>
    public int MinColumnCount
    {
        get => (int)GetValue(MinColumnCountProperty);
        set => SetValue(MinColumnCountProperty, value);
    }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGalleryCategoryAutomationPeer(this);

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) =>
        throw new NotSupportedException("RibbonGalleryCategory.ReceiveWeakEvent is not implemented by RPF yet.");
}
