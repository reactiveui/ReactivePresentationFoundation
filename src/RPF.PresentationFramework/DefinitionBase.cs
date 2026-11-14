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

    /// <summary>Gets or sets the size the track itself needs, which a shared track may be laid out larger than.</summary>
    internal double MeasuredSize { get; set; }

    /// <summary>Gets or sets the arranged track size.</summary>
    internal double ActualSize { get; set; }

    /// <summary>Gets or sets the offset published by the most recent arrangement.</summary>
    internal double FinalOffset { get; set; }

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

    /// <summary>Invalidates the owning grid when a track sizing property changes.</summary>
    /// <param name="d">The changed definition.</param>
    /// <param name="e">The property change.</param>
    internal static void OnTrackSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DefinitionBase)d).Owner?.InvalidateMeasure();

    /// <summary>Attaches the definition to a grid.</summary>
    /// <param name="owner">The owner.</param>
    internal void Attach(Grid owner)
    {
        Owner = owner;
        FinalOffset = 0;
        Parent = owner;
        ActualSize = 0;
        MeasuredSize = 0;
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
