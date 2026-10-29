// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides shared grid definition ownership and invalidation.</summary>
public abstract class DefinitionBase : FrameworkContentElement
{
    /// <summary>Initializes a new instance of the <see cref="DefinitionBase"/> class.</summary>
    internal DefinitionBase()
    {
    }

    /// <summary>Gets the owning grid.</summary>
    internal Grid? Owner { get; private set; }

    /// <summary>Gets or sets the measured track size.</summary>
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
    internal static bool IsMinimum(object? value) => value is double number && double.IsFinite(number) && number >= 0;

    /// <summary>Validates a maximum track length.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is valid.</returns>
    internal static bool IsMaximum(object? value) => value is double number && !double.IsNaN(number) && number >= 0;

    /// <summary>Attaches the definition to a grid.</summary>
    /// <param name="owner">The owner.</param>
    internal void Attach(Grid? owner)
    {
        Owner = owner;
        FinalOffset = 0;
        Parent = owner;
        ActualSize = 0;
        MeasuredSize = 0;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        Owner?.InvalidateMeasure();
    }
}
