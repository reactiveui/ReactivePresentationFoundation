// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shapes;

/// <summary>Draws the fill and outline of an arbitrary geometry.</summary>
public sealed class Path : Shape
{
    /// <summary>Identifies the Data dependency property.</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data),
        typeof(Geometry),
        typeof(Path),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnDataChanged));

    /// <summary>Observes stream content in the original Data graph.</summary>
    private GeometryResourceObserver? _dataObserver;

    /// <summary>Gets or sets the geometry drawn by the path.</summary>
    public Geometry? Data { get => (Geometry?)GetValue(DataProperty); set => SetValue(DataProperty, value); }

    /// <summary>Gets a value that indicates whether the path has data to draw.</summary>
    /// <returns>True when data is set.</returns>
    internal override bool HasGeometry => Data is not null;

    /// <summary>Gets the path data, or an empty geometry when no data is set.</summary>
    protected override Geometry DefiningGeometry => Data ?? Geometry.Empty;

    /// <summary>Replaces the stream observer when the Data resource changes.</summary>
    /// <param name="owner">The path whose data changed.</param>
    /// <param name="args">The property change.</param>
    private static void OnDataChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var path = (Path)owner;
        path._dataObserver?.Dispose();
        path._dataObserver = args.NewValue is Geometry geometry
            ? new GeometryResourceObserver(geometry, path, static target => ((Path)target).InvalidateStreamContent())
            : null;
    }

    /// <summary>Refreshes layout and rendering after retained stream content changes.</summary>
    private void InvalidateStreamContent()
    {
        InvalidateMeasure();
        InvalidateVisual();
    }
}
