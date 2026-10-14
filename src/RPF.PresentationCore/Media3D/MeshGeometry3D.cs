// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Describes a triangle mesh using double-precision positions and indexed vertices.</summary>
public sealed class MeshGeometry3D : Geometry3D
{
    /// <summary>Identifies the Positions dependency property.</summary>
    public static readonly DependencyProperty PositionsProperty = DependencyProperty.Register(
        nameof(Positions),
        typeof(Point3DCollection),
        typeof(MeshGeometry3D),
        new(CreateEmpty<Point3DCollection>()));

    /// <summary>Identifies the Normals dependency property.</summary>
    public static readonly DependencyProperty NormalsProperty = DependencyProperty.Register(
        nameof(Normals),
        typeof(Vector3DCollection),
        typeof(MeshGeometry3D),
        new(CreateEmpty<Vector3DCollection>()));

    /// <summary>Identifies the TextureCoordinates dependency property.</summary>
    public static readonly DependencyProperty TextureCoordinatesProperty = DependencyProperty.Register(
        nameof(TextureCoordinates),
        typeof(PointCollection),
        typeof(MeshGeometry3D),
        new(CreateEmpty<PointCollection>()));

    /// <summary>Identifies the TriangleIndices dependency property.</summary>
    public static readonly DependencyProperty TriangleIndicesProperty = DependencyProperty.Register(
        nameof(TriangleIndices),
        typeof(Int32Collection),
        typeof(MeshGeometry3D),
        new(CreateEmpty<Int32Collection>()));

    /// <summary>Selects cloning of base values.</summary>
    private const int BaseClone = 0;

    /// <summary>Selects cloning of current values.</summary>
    private const int CurrentClone = 1;

    /// <summary>Selects freezing of base values.</summary>
    private const int FrozenBaseClone = 2;

    /// <summary>Selects freezing of current values.</summary>
    private const int FrozenCurrentClone = 3;

    /// <summary>Stores the observed per-owner Positions default.</summary>
    private Point3DCollection? _defaultPositions;

    /// <summary>Stores the listener that promotes an edited Positions default.</summary>
    private EventHandler? _defaultPositionsChanged;

    /// <summary>Stores the observed per-owner Normals default.</summary>
    private Vector3DCollection? _defaultNormals;

    /// <summary>Stores the listener that promotes an edited Normals default.</summary>
    private EventHandler? _defaultNormalsChanged;

    /// <summary>Stores the observed per-owner TextureCoordinates default.</summary>
    private PointCollection? _defaultTextureCoordinates;

    /// <summary>Stores the listener that promotes an edited TextureCoordinates default.</summary>
    private EventHandler? _defaultTextureCoordinatesChanged;

    /// <summary>Stores the observed per-owner TriangleIndices default.</summary>
    private Int32Collection? _defaultTriangleIndices;

    /// <summary>Stores the listener that promotes an edited TriangleIndices default.</summary>
    private EventHandler? _defaultTriangleIndicesChanged;

    /// <summary>Stores the cached position bounds.</summary>
    private Rect3D _bounds;

    /// <summary>Indicates whether the mutable bounds cache is valid.</summary>
    private bool _boundsValid;

    /// <summary>Initializes a new instance of the <see cref="MeshGeometry3D"/> class with owned default collections.</summary>
    public MeshGeometry3D()
    {
        _ = Positions;
        _ = Normals;
        _ = TextureCoordinates;
        _ = TriangleIndices;
    }

    /// <summary>Gets or sets the Positions value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF MeshGeometry3D.Positions contract exposes both get and set accessors.")]
    public Point3DCollection Positions
    {
        get => (Point3DCollection)GetValue(PositionsProperty)!;
        set => SetValue(PositionsProperty, value);
    }

    /// <summary>Gets or sets the Normals value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF MeshGeometry3D.Normals contract exposes both get and set accessors.")]
    public Vector3DCollection Normals
    {
        get => (Vector3DCollection)GetValue(NormalsProperty)!;
        set => SetValue(NormalsProperty, value);
    }

    /// <summary>Gets or sets the TextureCoordinates value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF MeshGeometry3D.TextureCoordinates contract exposes both get and set accessors.")]
    public PointCollection TextureCoordinates
    {
        get => (PointCollection)GetValue(TextureCoordinatesProperty)!;
        set => SetValue(TextureCoordinatesProperty, value);
    }

    /// <summary>Gets or sets the TriangleIndices value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF MeshGeometry3D.TriangleIndices contract exposes both get and set accessors.")]
    public Int32Collection TriangleIndices
    {
        get => (Int32Collection)GetValue(TriangleIndicesProperty)!;
        set => SetValue(TriangleIndicesProperty, value);
    }

    /// <inheritdoc/>
    public override Rect3D Bounds
    {
        get
        {
            ReadPreamble();
            if (_boundsValid)
            {
                return _bounds;
            }

            var bounds = CalculateBounds();
            if (!IsFrozen)
            {
                _bounds = bounds;
                _boundsValid = true;
            }

            return bounds;
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The mutable copy.</returns>
    public new MeshGeometry3D Clone() => (MeshGeometry3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The mutable copy.</returns>
    public new MeshGeometry3D CloneCurrentValue() => (MeshGeometry3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
    {
        if (ReferenceEquals(dependencyProperty, PositionsProperty))
        {
            return ReadDefault(ref _defaultPositions, ref _defaultPositionsChanged);
        }

        if (ReferenceEquals(dependencyProperty, NormalsProperty))
        {
            return ReadDefault(ref _defaultNormals, ref _defaultNormalsChanged);
        }

        if (ReferenceEquals(dependencyProperty, TextureCoordinatesProperty))
        {
            return ReadDefault(ref _defaultTextureCoordinates, ref _defaultTextureCoordinatesChanged);
        }

        return ReferenceEquals(dependencyProperty, TriangleIndicesProperty)
            ? ReadDefault(ref _defaultTriangleIndices, ref _defaultTriangleIndicesChanged)
            : base.ResolveFallbackValue(dependencyProperty);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        ReleaseDefault(args, PositionsProperty, ref _defaultPositions, ref _defaultPositionsChanged);
        ReleaseDefault(args, NormalsProperty, ref _defaultNormals, ref _defaultNormalsChanged);
        ReleaseDefault(args, TextureCoordinatesProperty, ref _defaultTextureCoordinates, ref _defaultTextureCoordinatesChanged);
        ReleaseDefault(args, TriangleIndicesProperty, ref _defaultTriangleIndices, ref _defaultTriangleIndicesChanged);
    }

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyDefaults((MeshGeometry3D)sourceFreezable, BaseClone);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyDefaults((MeshGeometry3D)sourceFreezable, CurrentClone);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyDefaults((MeshGeometry3D)sourceFreezable, FrozenBaseClone);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyDefaults((MeshGeometry3D)sourceFreezable, FrozenCurrentClone);
    }

    /// <inheritdoc/>
    protected override void OnChanged()
    {
        _boundsValid = false;
        base.OnChanged();
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new MeshGeometry3D();

    /// <summary>Creates a frozen metadata default.</summary>
    /// <typeparam name="T">The collection type.</typeparam>
    /// <returns>The frozen empty collection.</returns>
    private static T CreateEmpty<T>()
        where T : Freezable, new()
    {
        T value = new();
        value.Freeze();
        return value;
    }

    /// <summary>Clones a collection through the active graph operation.</summary>
    /// <typeparam name="T">The collection type.</typeparam>
    /// <param name="source">The original collection.</param>
    /// <param name="mode">The graph cloning mode.</param>
    /// <returns>The cloned collection.</returns>
    private static T CopyCollection<T>(T source, int mode)
        where T : Freezable => (T)(mode switch
        {
            BaseClone => source.Clone(),
            CurrentClone => source.CloneCurrentValue(),
            FrozenBaseClone => source.GetAsFrozen(),
            _ => source.GetCurrentValueAsFrozen(),
        });

    /// <summary>Computes bounds without writing to a frozen mesh.</summary>
    /// <returns>The union of the current positions.</returns>
    private Rect3D CalculateBounds()
    {
        var bounds = Rect3D.Empty;
        if (Positions is { } positions)
        {
            foreach (var point in positions)
            {
                bounds.Union(point);
            }
        }

        return bounds;
    }

    /// <summary>Creates an observed per-owner default without creating a local value.</summary>
    /// <typeparam name="T">The collection type.</typeparam>
    /// <param name="value">The cached default.</param>
    /// <param name="listener">The promotion subscription.</param>
    /// <returns>The owned default.</returns>
    private T ReadDefault<T>(ref T? value, ref EventHandler? listener)
        where T : Freezable, new()
    {
        if (value is null)
        {
            value = new();
            OnFreezablePropertyChanged(null, value);
            listener = Listen(value);
        }

        return value;
    }

    /// <summary>Subscribes to the first edit of a mutable default.</summary>
    /// <param name="value">The owned default.</param>
    /// <returns>The subscription, or null for frozen defaults.</returns>
    private EventHandler? Listen(Freezable value) => DefaultCollectionPromotion.Listen(
        this,
        value,
        static (owner, child) => ((MeshGeometry3D)owner).PromoteCollection(child));

    /// <summary>Detaches a cached default when a dependency property replaces it.</summary>
    /// <typeparam name="T">The collection type.</typeparam>
    /// <param name="args">The dependency property change.</param>
    /// <param name="property">The collection dependency property.</param>
    /// <param name="value">The cached default.</param>
    /// <param name="listener">The promotion subscription.</param>
    private void ReleaseDefault<T>(DependencyPropertyChangedEventArgs args, DependencyProperty property, ref T? value, ref EventHandler? listener)
        where T : Freezable
    {
        if (!ReferenceEquals(args.Property, property) || value is null || ReferenceEquals(args.NewValue, value))
        {
            return;
        }

        DefaultCollectionPromotion.Remove(value, listener);
        listener = null;
        OnFreezablePropertyChanged(value, null);
        value = null;
    }

    /// <summary>Copies observed defaults without promoting them to local values.</summary>
    /// <param name="source">The original mesh.</param>
    /// <param name="mode">The graph cloning mode.</param>
    private void CopyDefaults(MeshGeometry3D source, int mode)
    {
        if (!HasLocalValue(PositionsProperty) && source._defaultPositions is { } originalPositions)
        {
            ReplaceDefault(PositionsProperty, originalPositions, mode, ref _defaultPositions, ref _defaultPositionsChanged);
        }

        if (!HasLocalValue(NormalsProperty) && source._defaultNormals is { } originalNormals)
        {
            ReplaceDefault(NormalsProperty, originalNormals, mode, ref _defaultNormals, ref _defaultNormalsChanged);
        }

        if (!HasLocalValue(TextureCoordinatesProperty) && source._defaultTextureCoordinates is { } originalTextureCoordinates)
        {
            ReplaceDefault(TextureCoordinatesProperty, originalTextureCoordinates, mode, ref _defaultTextureCoordinates, ref _defaultTextureCoordinatesChanged);
        }

        if (HasLocalValue(TriangleIndicesProperty) || source._defaultTriangleIndices is not { } originalTriangleIndices)
        {
            return;
        }

        ReplaceDefault(TriangleIndicesProperty, originalTriangleIndices, mode, ref _defaultTriangleIndices, ref _defaultTriangleIndicesChanged);
    }

    /// <summary>Replaces a constructor default with an observed graph copy.</summary>
    /// <typeparam name="T">The collection type.</typeparam>
    /// <param name="property">The collection dependency property.</param>
    /// <param name="source">The original default.</param>
    /// <param name="mode">The graph cloning mode.</param>
    /// <param name="value">The cached default.</param>
    /// <param name="listener">The promotion subscription.</param>
    private void ReplaceDefault<T>(DependencyProperty property, T source, int mode, ref T? value, ref EventHandler? listener)
        where T : Freezable
    {
        var copy = CopyCollection(source, mode);
        DefaultCollectionPromotion.Remove(value, listener);
        OnFreezablePropertyChanged(value, copy);
        value = copy;
        listener = Listen(copy);
        _ = GetValue(property);
    }

    /// <summary>Promotes the edited collection that is still an owned default.</summary>
    /// <param name="child">The edited collection.</param>
    private void PromoteCollection(Freezable child)
    {
        PromoteDefault(PositionsProperty, child, ref _defaultPositions, ref _defaultPositionsChanged);
        PromoteDefault(NormalsProperty, child, ref _defaultNormals, ref _defaultNormalsChanged);
        PromoteDefault(TextureCoordinatesProperty, child, ref _defaultTextureCoordinates, ref _defaultTextureCoordinatesChanged);
        PromoteDefault(TriangleIndicesProperty, child, ref _defaultTriangleIndices, ref _defaultTriangleIndicesChanged);
    }

    /// <summary>Moves an edited default into local dependency property storage.</summary>
    /// <typeparam name="T">The collection type.</typeparam>
    /// <param name="property">The collection dependency property.</param>
    /// <param name="child">The edited collection.</param>
    /// <param name="value">The cached default.</param>
    /// <param name="listener">The promotion subscription.</param>
    private void PromoteDefault<T>(DependencyProperty property, Freezable child, ref T? value, ref EventHandler? listener)
        where T : Freezable
    {
        if (!ReferenceEquals(value, child))
        {
            return;
        }

        SetValue(property, child);
        DefaultCollectionPromotion.Remove(child, listener);
        listener = null;
        OnFreezablePropertyChanged(value, null);
        value = null;
    }
}
