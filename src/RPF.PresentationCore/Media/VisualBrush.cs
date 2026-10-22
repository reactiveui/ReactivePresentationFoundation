// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines tile content using a visual.</summary>
/// <remarks>Automatic detached-content layout and visual-brush rendering are not implemented.</remarks>
public sealed class VisualBrush : TileBrush
{
    /// <summary>Identifies the Visual dependency property.</summary>
    public static readonly DependencyProperty VisualProperty = DependencyProperty.Register(nameof(Visual), typeof(Visual), typeof(VisualBrush), new((object?)null));

    /// <summary>Identifies the AutoLayoutContent dependency property.</summary>
    public static readonly DependencyProperty AutoLayoutContentProperty = DependencyProperty.Register(nameof(AutoLayoutContent), typeof(bool), typeof(VisualBrush), new(true));

    /// <summary>Initializes a new instance of the <see cref="VisualBrush"/> class.</summary>
    public VisualBrush()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VisualBrush"/> class with content.</summary>
    /// <param name="visual">The optional visual content.</param>
    public VisualBrush(Visual? visual) => Visual = visual;

    /// <summary>Gets or sets the visual used as tile content.</summary>
    public Visual? Visual
    {
        get => (Visual?)GetValue(VisualProperty);
        set => SetValue(VisualProperty, value);
    }

    /// <summary>Gets or sets whether automatic content layout is requested.</summary>
    /// <remarks>The value is retained; detached-content layout is not scheduled.</remarks>
    public bool AutoLayoutContent
    {
        get => (bool)GetValue(AutoLayoutContentProperty)!;
        set => SetValue(AutoLayoutContentProperty, value);
    }

    /// <summary>Creates a mutable copy of base values, retaining the visual reference.</summary>
    /// <returns>The independent brush.</returns>
    public new VisualBrush Clone() => (VisualBrush)base.Clone();

    /// <summary>Creates a mutable copy of current values, retaining the visual reference.</summary>
    /// <returns>The independent brush.</returns>
    public new VisualBrush CloneCurrentValue() => (VisualBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new VisualBrush();

    /// <inheritdoc/>
    protected override void GetContentBounds(out Rect contentBounds)
    {
        ReadPreamble();
        if (Visual is not { } visual)
        {
            contentBounds = Rect.Empty;
            return;
        }

        contentBounds = VisualTreeHelper.GetDescendantBounds(visual);
        if (contentBounds.IsEmpty)
        {
            return;
        }

        contentBounds.Offset(visual.Bounds.X, visual.Bounds.Y);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1181", Justification = "WPF declares this protected override on VisualBrush; preserve its declared API shape.")]
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) => base.OnPropertyChanged(e);
}
