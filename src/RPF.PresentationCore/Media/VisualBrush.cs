// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines tile content using a visual.</summary>
/// <remarks>Schedules detached UIElement layout; rendering is supplied by the presentation backend.</remarks>
public sealed class VisualBrush : TileBrush
{
    /// <summary>Identifies the Visual dependency property.</summary>
    public static readonly DependencyProperty VisualProperty = DependencyProperty.Register(nameof(Visual), typeof(Visual), typeof(VisualBrush), new((object?)null));

    /// <summary>Identifies the AutoLayoutContent dependency property.</summary>
    public static readonly DependencyProperty AutoLayoutContentProperty = DependencyProperty.Register(nameof(AutoLayoutContent), typeof(bool), typeof(VisualBrush), new(true));

    /// <summary>Retains the current one-shot layout request.</summary>
    private DetachedVisualLayoutRequest? _layoutRequest;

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
    /// <remarks>Detached content is measured without constraints and arranged at its desired size.</remarks>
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

    /// <summary>Checks whether a scheduled request still owns detached content.</summary>
    /// <param name="request">The request identity.</param>
    /// <param name="element">The original content.</param>
    /// <returns>Whether layout is still permitted.</returns>
    internal bool OwnsLayoutRequest(DetachedVisualLayoutRequest request, UIElement element) =>
        ReferenceEquals(_layoutRequest, request) && AutoLayoutContent && ReferenceEquals(Visual, element)
        && element.VisualParent is null && !element.IsPresentationRoot && !Dispatcher.HasShutdownStarted;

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
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != VisualProperty && e.Property != AutoLayoutContentProperty)
        {
            return;
        }

        _layoutRequest?.Cancel();
        _layoutRequest = null;
        if (!AutoLayoutContent || Visual is not UIElement { VisualParent: null, IsPresentationRoot: false } element || Dispatcher.HasShutdownStarted)
        {
            return;
        }

        var request = new DetachedVisualLayoutRequest(this, element);
        _layoutRequest = request;
        request.Schedule();
    }
}
