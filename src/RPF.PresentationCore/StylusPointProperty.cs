// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 StylusPointProperty.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable

/// <summary>Identifies a stylus point property and whether it represents a button.</summary>
public class StylusPointProperty
{
    /// <summary>The property identifier.</summary>
    private readonly Guid _id;

    /// <summary>Whether the property represents a button.</summary>
    private readonly bool _isButton;

    /// <summary>Initializes a new instance of the <see cref="StylusPointProperty"/> class.</summary>
    /// <param name="identifier">The property identifier.</param>
    /// <param name="isButton">Whether the property represents a button.</param>
    public StylusPointProperty(Guid identifier, bool isButton)
    {
        Validate(identifier, isButton);
        _id = identifier;
        _isButton = isButton;
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointProperty"/> class from existing metadata.</summary>
    /// <param name="stylusPointProperty">The metadata to copy.</param>
    protected StylusPointProperty(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        Validate(stylusPointProperty.Id, stylusPointProperty.IsButton);
        _id = stylusPointProperty.Id;
        _isButton = stylusPointProperty.IsButton;
    }

    /// <summary>Gets the property identifier.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public Guid Id => _id;

    /// <summary>Gets a value indicating whether the property represents a button.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public bool IsButton => _isButton;

    /// <summary>Returns the canonical diagnostic name and button classification.</summary>
    /// <returns>The diagnostic representation.</returns>
    public override string ToString() =>
        $"{{Id={StylusPointPropertyIds.GetStringRepresentation(Id)}, IsButton={IsButton.ToString(CultureInfo.InvariantCulture)}}}";

    /// <summary>Validates the button classification for a known property identifier.</summary>
    /// <param name="identifier">The property identifier.</param>
    /// <param name="isButton">Whether the property represents a button.</param>
    private static void Validate(Guid identifier, bool isButton)
    {
        if (StylusPointPropertyIds.IsKnownButton(identifier))
        {
            if (!isButton)
            {
                throw new ArgumentException("The specified GUID represents a button, so isButton must be true.", nameof(isButton));
            }
        }
        else if (StylusPointPropertyIds.IsKnownId(identifier) && isButton)
        {
            throw new ArgumentException("The specified GUID does not represent a button, so isButton must be false.", nameof(isButton));
        }
    }
}
