// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;
using System.Windows.Media.Effects;

namespace System.Windows.Media;

/// <summary>Retains an ordered drawing graph with a shared clip and transformation.</summary>
[ContentProperty(nameof(Children))]
public sealed class DrawingGroup : Drawing
{
    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(DrawingCollection),
        typeof(DrawingGroup),
        PropertyMetadata.CreateFreezableDefault(CreateDefaultChildren()));

    /// <summary>Identifies the ClipGeometry dependency property.</summary>
    public static readonly DependencyProperty ClipGeometryProperty = DependencyProperty.Register(
        nameof(ClipGeometry),
        typeof(Geometry),
        typeof(DrawingGroup),
        new((object?)null));

    /// <summary>Identifies the Opacity dependency property.</summary>
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Register(
        nameof(Opacity),
        typeof(double),
        typeof(DrawingGroup),
        new(1.0));

    /// <summary>Identifies the OpacityMask dependency property.</summary>
    public static readonly DependencyProperty OpacityMaskProperty = DependencyProperty.Register(
        nameof(OpacityMask),
        typeof(Brush),
        typeof(DrawingGroup),
        new((object?)null));

    /// <summary>Identifies the Transform dependency property.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(
        nameof(Transform),
        typeof(Transform),
        typeof(DrawingGroup),
        new((object?)null));

    /// <summary>Identifies the GuidelineSet dependency property.</summary>
    public static readonly DependencyProperty GuidelineSetProperty = DependencyProperty.Register(
        nameof(GuidelineSet),
        typeof(GuidelineSet),
        typeof(DrawingGroup),
        new((object?)null));

    /// <summary>Identifies the legacy BitmapEffect dependency property.</summary>
    public static readonly DependencyProperty BitmapEffectProperty = DependencyProperty.Register(
        nameof(BitmapEffect),
        typeof(BitmapEffect),
        typeof(DrawingGroup),
        new((object?)null));

    /// <summary>Identifies the legacy BitmapEffectInput dependency property.</summary>
    public static readonly DependencyProperty BitmapEffectInputProperty = DependencyProperty.Register(
        nameof(BitmapEffectInput),
        typeof(BitmapEffectInput),
        typeof(DrawingGroup),
        new((object?)null));

    /// <summary>Tracks whether a recording context currently owns this group.</summary>
    private bool _open;

    /// <summary>Tracks whether recorded children append to the existing collection.</summary>
    private bool _openedForAppend;

    /// <summary>Gets or sets the ordered child drawings.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable Children collection.")]
    public DrawingCollection Children
    {
        get => (DrawingCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <summary>Gets or sets the group's clip in its local coordinate space.</summary>
    public Geometry? ClipGeometry
    {
        get => (Geometry?)GetValue(ClipGeometryProperty);
        set => SetValue(ClipGeometryProperty, value);
    }

    /// <summary>Gets or sets the retained group opacity.</summary>
    public double Opacity
    {
        get => (double)GetValue(OpacityProperty)!;
        set => SetValue(OpacityProperty, value);
    }

    /// <summary>Gets or sets the retained opacity mask.</summary>
    public Brush? OpacityMask
    {
        get => (Brush?)GetValue(OpacityMaskProperty);
        set => SetValue(OpacityMaskProperty, value);
    }

    /// <summary>Gets or sets the transformation applied after local clipping.</summary>
    public Transform? Transform
    {
        get => (Transform?)GetValue(TransformProperty);
        set => SetValue(TransformProperty, value);
    }

    /// <summary>Gets or sets the retained rendering guidelines.</summary>
    public GuidelineSet? GuidelineSet
    {
        get => (GuidelineSet?)GetValue(GuidelineSetProperty);
        set => SetValue(GuidelineSetProperty, value);
    }

    /// <summary>Gets or sets the retained legacy bitmap effect.</summary>
    public BitmapEffect? BitmapEffect
    {
        get => (BitmapEffect?)GetValue(BitmapEffectProperty);
        set => SetValue(BitmapEffectProperty, value);
    }

    /// <summary>Gets or sets the retained legacy bitmap effect input.</summary>
    public BitmapEffectInput? BitmapEffectInput
    {
        get => (BitmapEffectInput?)GetValue(BitmapEffectInputProperty);
        set => SetValue(BitmapEffectInputProperty, value);
    }

    /// <summary>Records replacement children, publishing them when the context closes.</summary>
    /// <returns>The retained recording context.</returns>
    public DrawingContext Open() => CreateRecordingContext(false);

    /// <summary>Records additional children, publishing them when the context closes.</summary>
    /// <returns>The retained recording context.</returns>
    public DrawingContext Append() => CreateRecordingContext(true);

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent drawing graph.</returns>
    public new DrawingGroup Clone() => (DrawingGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent drawing graph.</returns>
    public new DrawingGroup CloneCurrentValue() => (DrawingGroup)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect GetBoundsCore()
    {
        var bounds = Rect.Empty;
        if (Children is { } children)
        {
            foreach (var child in children)
            {
                bounds.Union(child.Bounds);
            }
        }

        if (ClipGeometry is { } clip)
        {
            bounds.Intersect(clip.Bounds);
        }

        return !bounds.IsEmpty && Transform is { } transform ? transform.TransformBounds(bounds) : bounds;
    }

    /// <summary>Commits a completed retained recording.</summary>
    /// <param name="children">The newly recorded child graph.</param>
    internal void Close(DrawingCollection children)
    {
        WritePreamble();
        if (!_openedForAppend)
        {
            Children = children;
        }
        else
        {
            var existing = Children ?? throw new InvalidOperationException("Cannot append to a null child collection.");
            if (existing.IsFrozen)
            {
                throw new InvalidOperationException("Cannot append to a frozen child collection.");
            }

            existing.TransactionalAppend(children);
        }

        _open = false;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DrawingGroup();

    /// <summary>Creates the immutable prototype used for per-owner child collections.</summary>
    /// <returns>The frozen empty collection.</returns>
    private static DrawingCollection CreateDefaultChildren()
    {
        var children = new DrawingCollection();
        children.Freeze();
        return children;
    }

    /// <summary>Opens a recording without changing the current children until publication.</summary>
    /// <param name="append">Whether publication appends children.</param>
    /// <returns>The recording context.</returns>
    private RPF.Presentation.DrawingRecorder CreateRecordingContext(bool append)
    {
        WritePreamble();
        if (_open)
        {
            throw new InvalidOperationException("The drawing group already has an open recording context.");
        }

        _open = true;
        _openedForAppend = append;
        return new(commands =>
        {
            try
            {
                Close(DrawingGroupRecording.Build(commands));
            }
            finally
            {
                _open = false;
            }
        });
    }
}
