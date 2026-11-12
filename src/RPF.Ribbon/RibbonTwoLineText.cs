// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon two line text.</summary>
[SuppressMessage("Design", "SST1484", Justification = "WPF declares a field that hides the inherited field of the same name.")]
[SuppressMessage("Design", "SST2305", Justification = "WPF declares these collection properties with public setters.")]
public class RibbonTwoLineText : Control
{
    /// <summary>Identifies the baseline offset dependency property.</summary>
    public static readonly DependencyProperty BaselineOffsetProperty = DependencyProperty.Register(nameof(BaselineOffset), typeof(double), typeof(RibbonTwoLineText));

    /// <summary>Identifies the has two lines dependency property.</summary>
    public static readonly DependencyProperty HasTwoLinesProperty = DependencyProperty.RegisterAttached("HasTwoLines", typeof(bool), typeof(RibbonTwoLineText));

    /// <summary>Identifies the line height dependency property.</summary>
    public static readonly DependencyProperty LineHeightProperty = DependencyProperty.Register(nameof(LineHeight), typeof(double), typeof(RibbonTwoLineText));

    /// <summary>Identifies the line stacking strategy dependency property.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty =
        DependencyProperty.Register(nameof(LineStackingStrategy), typeof(LineStackingStrategy), typeof(RibbonTwoLineText));

    /// <summary>Identifies the padding dependency property.</summary>
    public static new readonly DependencyProperty PaddingProperty = DependencyProperty.Register(nameof(Padding), typeof(Thickness), typeof(RibbonTwoLineText));

    /// <summary>Identifies the path data dependency property.</summary>
    public static readonly DependencyProperty PathDataProperty = DependencyProperty.RegisterAttached("PathData", typeof(Geometry), typeof(RibbonTwoLineText));

    /// <summary>Identifies the path fill dependency property.</summary>
    public static readonly DependencyProperty PathFillProperty = DependencyProperty.Register(nameof(PathFill), typeof(Brush), typeof(RibbonTwoLineText));

    /// <summary>Identifies the path stroke dependency property.</summary>
    public static readonly DependencyProperty PathStrokeProperty = DependencyProperty.Register(nameof(PathStroke), typeof(Brush), typeof(RibbonTwoLineText));

    /// <summary>Identifies the text alignment dependency property.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(nameof(TextAlignment), typeof(TextAlignment), typeof(RibbonTwoLineText));

    /// <summary>Identifies the text decorations dependency property.</summary>
    public static readonly DependencyProperty TextDecorationsProperty =
        DependencyProperty.Register(nameof(TextDecorations), typeof(TextDecorationCollection), typeof(RibbonTwoLineText));

    /// <summary>Identifies the text effects dependency property.</summary>
    public static readonly DependencyProperty TextEffectsProperty = DependencyProperty.Register(nameof(TextEffects), typeof(TextEffectCollection), typeof(RibbonTwoLineText));

    /// <summary>Identifies the text dependency property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(RibbonTwoLineText));

    /// <summary>Identifies the text trimming dependency property.</summary>
    public static readonly DependencyProperty TextTrimmingProperty = DependencyProperty.Register(nameof(TextTrimming), typeof(TextTrimming), typeof(RibbonTwoLineText));

    /// <summary>Gets or sets the baseline offset.</summary>
    public double BaselineOffset
    {
        get => (double)GetValue(BaselineOffsetProperty);
        set => SetValue(BaselineOffsetProperty, value);
    }

    /// <summary>Gets or sets the line height.</summary>
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    /// <summary>Gets or sets the line stacking strategy.</summary>
    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    /// <summary>Gets or sets the padding.</summary>
    public new Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>Gets or sets the path fill.</summary>
    public Brush PathFill
    {
        get => (Brush)GetValue(PathFillProperty);
        set => SetValue(PathFillProperty, value);
    }

    /// <summary>Gets or sets the path stroke.</summary>
    public Brush PathStroke
    {
        get => (Brush)GetValue(PathStrokeProperty);
        set => SetValue(PathStrokeProperty, value);
    }

    /// <summary>Gets or sets the text.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the text alignment.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Gets or sets the text decorations.</summary>
    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }

    /// <summary>Gets or sets the text effects.</summary>
    public TextEffectCollection TextEffects
    {
        get => (TextEffectCollection)GetValue(TextEffectsProperty);
        set => SetValue(TextEffectsProperty, value);
    }

    /// <summary>Gets or sets the text trimming.</summary>
    public TextTrimming TextTrimming
    {
        get => (TextTrimming)GetValue(TextTrimmingProperty);
        set => SetValue(TextTrimmingProperty, value);
    }

    /// <summary>Gets the has two lines.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool GetHasTwoLines(DependencyObject element) => (bool)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(HasTwoLinesProperty);

    /// <summary>Gets the path data.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The geometry.</returns>
    public static Geometry GetPathData(DependencyObject element) => (Geometry)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(PathDataProperty);

    /// <summary>Sets the has two lines.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetHasTwoLines(DependencyObject element, bool value) => (element ?? throw new ArgumentNullException(nameof(element))).SetValue(HasTwoLinesProperty, value);

    /// <summary>Sets the path data.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetPathData(DependencyObject element, Geometry value) => (element ?? throw new ArgumentNullException(nameof(element))).SetValue(PathDataProperty, value);

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTwoLineTextAutomationPeer(this);
}
