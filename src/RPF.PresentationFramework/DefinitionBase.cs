// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Provides shared grid definition ownership and invalidation.</summary>
[Localizability(LocalizationCategory.Ignore)]
public abstract partial class DefinitionBase : FrameworkContentElement
{
    /// <summary>Identifies the SharedSizeGroup property.</summary>
    public static readonly DependencyProperty SharedSizeGroupProperty = DependencyProperty.Register(
        nameof(SharedSizeGroup),
        typeof(string),
        typeof(DefinitionBase),
        new FrameworkPropertyMetadata(null, OnSharedSizeGroupChanged),
        IsSharedSizeGroupValid);

    /// <summary>The size the cells of the track needed while the grid measures.</summary>
    private double _minSize;

    /// <summary>Initializes a new instance of the <see cref="DefinitionBase"/> class.</summary>
    internal DefinitionBase()
    {
    }

    /// <summary>Gets or sets the name of the group whose tracks share a size.</summary>
    public string SharedSizeGroup
    {
        get => (string)GetValue(SharedSizeGroupProperty);
        set => SetValue(SharedSizeGroupProperty, value);
    }

    /// <summary>Gets the owning grid.</summary>
    internal Grid Owner { get; private set; }

    /// <summary>Gets or sets the index of the definition in its collection, or -1 when it is in none.</summary>
    internal int Index { get; set; } = -1;

    /// <summary>Gets or sets the layout time kind of the length, which differs from the kind of the user length when the grid measures to content.</summary>
    internal Grid.LayoutTimeSizeType SizeType { get; set; }

    /// <summary>Gets or sets the size that is the input constraint of the measure of the cells.</summary>
    internal double MeasureSize { get; set; }

    /// <summary>Gets or sets the cache that is used for various purposes while the sizes are calculated: sorting, caching and the final size.</summary>
    internal double SizeCache { get; set; }

    /// <summary>Gets or sets the offset from the left or top corner that the most recent arrangement published.</summary>
    internal double FinalOffset { get; set; }

    /// <summary>Gets the arranged size of the track.</summary>
    internal abstract double ActualSize { get; }

    /// <summary>Gets the length of the track that the user set, or that its shared size group imposes.</summary>
    internal GridLength UserSize => _sharedState is null ? Length : _sharedState.UserSize;

    /// <summary>Gets the minimum length that the user set.</summary>
    internal double UserMinSize => Minimum;

    /// <summary>Gets the maximum length that the user set.</summary>
    internal double UserMaxSize => Maximum;

    /// <summary>Gets the size the track prefers: its minimum size, or the measure size when the track is not an auto track and that is bigger.</summary>
    internal double PreferredSize
    {
        get
        {
            var preferredSize = MinSize;
            return SizeType != Grid.LayoutTimeSizeType.Auto && preferredSize < MeasureSize ? MeasureSize : preferredSize;
        }
    }

    /// <summary>Gets the minimum size of the track for the measure, which is the shared size when the track uses it and that is bigger.</summary>
    internal double MinSize
    {
        get
        {
            var minSize = _minSize;
            return _useSharedMinimum && _sharedState is not null && minSize < _sharedState.MinSize ? _sharedState.MinSize : minSize;
        }
    }

    /// <summary>Gets the minimum size of the track for the arrange, which also is the shared size while the layout has not updated the track.</summary>
    internal double MinSizeForArrange
    {
        get
        {
            var minSize = _minSize;
            return _sharedState is not null && (_useSharedMinimum || !_layoutWasUpdated) && minSize < _sharedState.MinSize ? _sharedState.MinSize : minSize;
        }
    }

    /// <summary>Gets the size the cells of the track needed, without the shared size.</summary>
    internal double RawMinSize => _minSize;

    /// <summary>Gets the requested track length.</summary>
    internal abstract GridLength Length { get; }

    /// <summary>Gets the minimum track length.</summary>
    internal abstract double Minimum { get; }

    /// <summary>Gets the maximum track length.</summary>
    internal abstract double Maximum { get; }

    /// <summary>Validates a minimum track length.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    internal static bool IsMinimum(object value) => value is double number && double.IsFinite(number) && number >= 0;

    /// <summary>Validates a maximum track length.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    internal static bool IsMaximum(object value) => value is double number && !double.IsNaN(number) && number >= 0;

    /// <summary>Invalidates the owning grid when the length of the track changes, and the whole group when the track shares its size.</summary>
    /// <param name="d">The changed definition.</param>
    /// <param name="e">The property change.</param>
    internal static void OnUserSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var definition = (DefinitionBase)d;
        if (definition.Owner is null)
        {
            return;
        }

        if (definition._sharedState is not null)
        {
            definition._sharedState.Invalidate();
            return;
        }

        // The kind of the length decides to which cell group a cell belongs, which the grid caches.
        if (((GridLength)e.OldValue).GridUnitType != ((GridLength)e.NewValue).GridUnitType)
        {
            definition.Owner.Invalidate();
            return;
        }

        definition.Owner.InvalidateMeasure();
    }

    /// <summary>Determines whether two sizes differ by no more than rounding.</summary>
    /// <param name="value1">The first size.</param>
    /// <param name="value2">The second size.</param>
    /// <returns>Whether the sizes are the same for layout.</returns>
    internal static bool AreClose(double value1, double value2)
    {
        if (double.IsInfinity(value1) && double.IsInfinity(value2) && Math.Sign(value1) == Math.Sign(value2))
        {
            return true;
        }

        var tolerance = (Math.Abs(value1) + Math.Abs(value2) + ClosePadding) * MachineEpsilon;
        var delta = value1 - value2;
        return -tolerance < delta && tolerance > delta;
    }

    /// <summary>Determines whether a size is greater than another or the same for layout.</summary>
    /// <param name="value1">The first size.</param>
    /// <param name="value2">The second size.</param>
    /// <returns>Whether the first size is greater than the second or close to it.</returns>
    internal static bool GreaterThanOrClose(double value1, double value2) => value1 > value2 || AreClose(value1, value2);

    /// <summary>Invalidates the owning grid when a track sizing property changes.</summary>
    /// <param name="d">The changed definition.</param>
    /// <param name="e">The property change.</param>
    internal static void OnTrackSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DefinitionBase)d).Owner?.InvalidateMeasure();

    /// <summary>Raises the minimum size of the track to a size.</summary>
    /// <param name="minSize">The size.</param>
    internal void UpdateMinSize(double minSize) => _minSize = Math.Max(_minSize, minSize);

    /// <summary>Sets the minimum size of the track.</summary>
    /// <param name="minSize">The size.</param>
    internal void SetMinSize(double minSize) => _minSize = minSize;

    /// <summary>Attaches the definition to a grid.</summary>
    /// <param name="owner">The owner.</param>
    internal void Attach(Grid owner)
    {
        Owner = owner;
        FinalOffset = 0;
        Parent = owner;
        SizeCache = 0;
        MeasureSize = 0;
        _minSize = 0;
        UpdateSharedState(owner);
    }

    /// <summary>Validates a shared size group name as an identifier that does not start with a digit.</summary>
    /// <param name="value">The requested name, where null means no group.</param>
    /// <returns>Whether the name is valid.</returns>
    private static bool IsSharedSizeGroupValid(object value)
    {
        if (value is null)
        {
            return true;
        }

        var id = (string)value;
        if (id.Length == 0)
        {
            return false;
        }

        for (var index = 0; index < id.Length; index++)
        {
            var character = id[index];
            var isDigit = char.IsDigit(character);
            if ((index == 0 && isDigit) || !(isDigit || char.IsLetter(character) || character == '_'))
            {
                return false;
            }
        }

        return true;
    }
}
#nullable restore annotations
