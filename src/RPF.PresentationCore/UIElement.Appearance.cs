// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace System.Windows;

/// <summary>Declares the appearance, layout notification and hit-testing members of an element.</summary>
public partial class UIElement
{
    /// <summary>Identifies the transform applied to the rendered element.</summary>
    public static readonly DependencyProperty RenderTransformProperty = DependencyProperty.Register(
        nameof(RenderTransform),
        typeof(Transform),
        typeof(UIElement),
        new UIPropertyMetadata(Transform.Identity, static (owner, _) => ((UIElement)owner).UpdateRenderTransform()));

    /// <summary>Identifies the origin of the render transform relative to the element bounds.</summary>
    public static readonly DependencyProperty RenderTransformOriginProperty = DependencyProperty.Register(
        nameof(RenderTransformOrigin),
        typeof(Point),
        typeof(UIElement),
        new UIPropertyMetadata(default(Point), static (owner, _) => ((UIElement)owner).UpdateRenderTransform()));

    /// <summary>Identifies the retired bitmap effect property.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 UIElement contract requires this obsolete field.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    public static readonly DependencyProperty BitmapEffectProperty = DependencyProperty.Register(
        nameof(BitmapEffect),
        typeof(BitmapEffect),
        typeof(UIElement),
        new UIPropertyMetadata(null, static (owner, args) => ((UIElement)owner).VisualBitmapEffect = (BitmapEffect?)args.NewValue!));

    /// <summary>Identifies the retired bitmap effect input property.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 UIElement contract requires this obsolete field.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    public static readonly DependencyProperty BitmapEffectInputProperty = DependencyProperty.Register(
        nameof(BitmapEffectInput),
        typeof(BitmapEffectInput),
        typeof(UIElement),
        new UIPropertyMetadata(null, static (owner, args) => ((UIElement)owner).VisualBitmapEffectInput = (BitmapEffectInput?)args.NewValue!));

    /// <summary>Identifies the pixel shader effect property.</summary>
    public static readonly DependencyProperty EffectProperty = DependencyProperty.Register(
        nameof(Effect),
        typeof(Effect),
        typeof(UIElement),
        new UIPropertyMetadata(null, static (owner, args) => ((UIElement)owner).VisualEffect = (Effect?)args.NewValue!));

    /// <summary>Identifies the opacity mask property.</summary>
    public static readonly DependencyProperty OpacityMaskProperty = DependencyProperty.Register(
        nameof(OpacityMask),
        typeof(Brush),
        typeof(UIElement),
        new UIPropertyMetadata(null, static (owner, args) => ((UIElement)owner).VisualOpacityMask = (Brush?)args.NewValue!));

    /// <summary>Identifies the property that snaps rendering to device pixels.</summary>
    public static readonly DependencyProperty SnapsToDevicePixelsProperty = DependencyProperty.Register(
        nameof(SnapsToDevicePixels),
        typeof(bool),
        typeof(UIElement),
        new UIPropertyMetadata(false, static (owner, _) => ((UIElement)owner).OnSnapsToDevicePixelsChanged()));

    /// <summary>The factor of the origin in the matrix that flips text about the center of its box.</summary>
    private const double FlipFactor = 2;

    /// <summary>The handlers of the layout updated event.</summary>
    private EventHandler? _layoutUpdated;

    /// <summary>Stores whether the visual transform currently holds the layout and render transform of this element.</summary>
    private bool _publishedRenderTransform;

    /// <summary>Occurs when the layout of the visual tree changes.</summary>
    public event EventHandler LayoutUpdated
    {
        add
        {
            VerifyAccess();
            if (_layoutUpdated is null)
            {
                GetLayoutState().AddLayoutUpdated(this);
            }

            _layoutUpdated += value;
        }

        remove
        {
            VerifyAccess();
            _layoutUpdated -= value;
        }
    }

    /// <summary>Gets or sets the transform applied to this element when it renders.</summary>
#nullable disable annotations
    public Transform RenderTransform
#nullable restore annotations
    {
        get => (Transform)GetValue(RenderTransformProperty)!;
        set => SetValue(RenderTransformProperty, value);
    }

    /// <summary>Gets or sets the center of the render transform relative to the element bounds.</summary>
    public Point RenderTransformOrigin
    {
        get => (Point)GetValue(RenderTransformOriginProperty)!;
        set => SetValue(RenderTransformOriginProperty, value);
    }

    /// <summary>Gets or sets the retired bitmap effect.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 UIElement contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffect BitmapEffect
#nullable restore annotations
    {
        get => (BitmapEffect)GetValue(BitmapEffectProperty)!;
        set => SetValue(BitmapEffectProperty, value);
    }

    /// <summary>Gets or sets the retired bitmap effect input.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 UIElement contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffectInput BitmapEffectInput
#nullable restore annotations
    {
        get => (BitmapEffectInput)GetValue(BitmapEffectInputProperty)!;
        set => SetValue(BitmapEffectInputProperty, value);
    }

    /// <summary>Gets or sets the pixel shader effect applied to this element.</summary>
#nullable disable annotations
    public Effect Effect
#nullable restore annotations
    {
        get => (Effect)GetValue(EffectProperty)!;
        set => SetValue(EffectProperty, value);
    }

    /// <summary>Gets or sets the brush whose alpha channel masks this element.</summary>
#nullable disable annotations
    public Brush OpacityMask
#nullable restore annotations
    {
        get => (Brush)GetValue(OpacityMaskProperty)!;
        set => SetValue(OpacityMaskProperty, value);
    }

    /// <summary>Gets or sets whether rendering snaps to device pixels.</summary>
    public bool SnapsToDevicePixels
    {
        get => (bool)GetValue(SnapsToDevicePixelsProperty)!;
        set => SetValue(SnapsToDevicePixelsProperty, value);
    }

    /// <summary>Gets whether any handler is attached to the layout updated event.</summary>
    internal bool HasLayoutUpdatedHandlers => _layoutUpdated is not null;

    /// <summary>Gets whether glyphs are drawn under a mirror transform of this element and have to be flipped back about their own box.</summary>
    internal virtual bool IsMirroredForText => false;

    /// <summary>Returns the element at a point that can receive input.</summary>
    /// <param name="point">The point in this element's coordinate space.</param>
    /// <returns>The enabled element at the point, otherwise the topmost input element, or null.</returns>
#nullable disable annotations
    public IInputElement InputHitTest(Point point)
#nullable restore annotations
    {
        VerifyAccess();
        var hit = HitTestInput(point, out var staleContentHost);
        if (!staleContentHost)
        {
            return hit!;
        }

        // As WPF does, where layout runs before input, a text host answers from current layout.
        UpdateLayout();
        return HitTestInput(point, out _)!;
    }

    /// <summary>Translates a point in this element's coordinates to another element's coordinates.</summary>
    /// <param name="point">The point in this element's coordinate space.</param>
    /// <param name="relativeTo">The element whose coordinate space is the target.</param>
    /// <returns>The translated point.</returns>
    public Point TranslatePoint(Point point, UIElement relativeTo)
    {
        ArgumentNullException.ThrowIfNull(relativeTo);
        return TransformToVisual(relativeTo).Transform(point);
    }

    /// <summary>Raises the layout updated event.</summary>
    internal void RaiseLayoutUpdated() => _layoutUpdated?.Invoke(this, EventArgs.Empty);

    /// <summary>Combines the render transform with its origin and publishes it as the visual transform.</summary>
    internal void UpdateRenderTransform()
    {
        var matrix = GetLayoutTransformMatrix();
        var transform = RenderTransform;
        if (!(transform?.Value.IsIdentity ?? true))
        {
            var origin = RenderTransformOrigin;
            var x = origin.X * RenderSize.Width;
            var y = origin.Y * RenderSize.Height;
            matrix.Translate(-x, -y);
            matrix *= transform.Value;
            matrix.Translate(x, y);
        }

        matrix *= GetParentContentMatrix();

        if (matrix.IsIdentity)
        {
            if (_publishedRenderTransform)
            {
                _publishedRenderTransform = false;
                VisualTransform = null!;
            }

            return;
        }

        if (_publishedRenderTransform && VisualTransform is MatrixTransform current && current.Matrix == matrix)
        {
            return;
        }

        _publishedRenderTransform = true;
        VisualTransform = new MatrixTransform(matrix);
    }

    /// <summary>Gets the matrix that maps the arranged local space into the layout space of the parent before the render transform applies.</summary>
    /// <returns>The identity for elements without layout transforms or mirroring.</returns>
    internal virtual Matrix GetLayoutTransformMatrix() => Matrix.Identity;

    /// <summary>Gets the matrix a layout parent applies to this element and to its offset after layout, as WPF does with the container visual of a Viewbox.</summary>
    /// <returns>The identity unless the parent scales its content.</returns>
    internal virtual Matrix GetParentContentMatrix() => Matrix.Identity;

    /// <summary>Gets the horizontal extent of a text command, about whose center the command is flipped in a mirrored element.</summary>
    /// <param name="command">The recorded command.</param>
    /// <returns>The left edge and width, or null for a command that is not text.</returns>
    private static (double Left, double Width)? GetTextBox(DrawCommand command) => command switch
    {
        FormattedTextDrawCommand text => (text.Origin.X, text.Text.WidthIncludingTrailingWhitespace),
        TextDrawCommand text when TextServices.Measurer is not null => (text.Origin.X, TextServices.Measure(text.Text, text.FontSize).Width),
        _ => null,
    };

    /// <summary>Copies the commands of a recording, flipping text back where the element is mirrored so that glyphs are not drawn reversed.</summary>
    /// <param name="recorded">The recorded commands.</param>
    /// <returns>The commands to retain.</returns>
    private DrawCommand[] CopyRecordedCommands(IReadOnlyList<DrawCommand> recorded)
    {
        var mirrored = IsMirroredForText;
        var commands = new List<DrawCommand>(recorded.Count);
        foreach (var command in recorded)
        {
            if (mirrored && GetTextBox(command) is { } box)
            {
                var flip = new MatrixTransform(-1, 0, 0, 1, (FlipFactor * box.Left) + box.Width, 0);
                flip.Freeze();
                commands.Add(new RPF.Presentation.TransformDrawCommand(flip));
                commands.Add(command);
                commands.Add(new PopDrawCommand());
                continue;
            }

            commands.Add(command);
        }

        return [.. commands];
    }

    /// <summary>Asks a content host for the content element at a point of this element.</summary>
    /// <param name="host">The content host the point is over.</param>
    /// <param name="visual">The visual of the host.</param>
    /// <param name="point">The point in this element's coordinate space.</param>
    /// <returns>The content or embedded element the host reports, or null when the host reports none.</returns>
    private IInputElement? HitContent(IContentHost host, DependencyObject visual, Point point) =>
        host.InputHitTest(visual is UIElement element && !ReferenceEquals(element, this) ? TranslatePoint(point, element) : point);

    /// <summary>Finds the element at a point that can receive input.</summary>
    /// <param name="point">The point in this element's coordinate space.</param>
    /// <param name="staleContentHost">Whether a content host under the point has no current layout, so that it could not tell its content.</param>
    /// <returns>The enabled element at the point, otherwise the topmost input element, or null.</returns>
    private IInputElement? HitTestInput(Point point, out bool staleContentHost)
    {
        IInputElement? first = null;
        var stale = false;

        // As WPF's input hit test filter does, skip an element that is not hit-test visible, with its children. The geometric
        // VisualTreeHelper.HitTest still finds such elements.
        VisualTreeHelper.HitTest(
            this,
            static node => node is UIElement { IsHitTestVisible: false } ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue,
            result =>
            {
                for (var visual = result.VisualHit; visual is not null; visual = VisualTreeHelper.GetParent(visual))
                {
                    if (visual is not IInputElement input)
                    {
                        continue;
                    }

                    if (visual is IContentHost host && input.IsEnabled)
                    {
                        stale |= visual is UIElement { IsMeasureValid: false } or UIElement { IsArrangeValid: false };
                        if (HitContent(host, visual, point) is { } content)
                        {
                            first = content;
                            return HitTestResultBehavior.Stop;
                        }
                    }

                    first ??= input;
                    if (input.IsEnabled)
                    {
                        first = input;
                        return HitTestResultBehavior.Stop;
                    }

                    break;
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(point));
        staleContentHost = stale;
        return first;
    }
}
