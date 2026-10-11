// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents an immutable (name, description) pair of locale-specific strings for an unsigned publish license.</summary>
public class LocalizedNameDescriptionPair
{
    /// <summary>The localized name.</summary>
    private readonly string _name;

    /// <summary>The localized description.</summary>
    private readonly string _description;

    /// <summary>Initializes a new instance of the <see cref="LocalizedNameDescriptionPair"/> class.</summary>
    /// <param name="name">The localized name.</param>
    /// <param name="description">The localized description.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="description"/> is <see langword="null"/>.</exception>
    public LocalizedNameDescriptionPair(string name, string description)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(description);

        _name = name;
        _description = description;
    }

    /// <summary>Gets the localized name.</summary>
    public string Name => _name;

    /// <summary>Gets the localized description.</summary>
    public string Description => _description;

    /// <summary>Determines whether the specified object is an equal pair of the same type.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns><see langword="true"/> when both name and description match ordinally; otherwise <see langword="false"/>.</returns>
    public override bool Equals(object obj)
    {
        if (obj is not LocalizedNameDescriptionPair other || obj.GetType() != GetType())
        {
            return false;
        }

        return string.Equals(other.Name, Name, StringComparison.Ordinal) &&
               string.Equals(other.Description, Description, StringComparison.Ordinal);
    }

    /// <summary>Gets a hash code that is consistent with <see cref="Equals(object)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => Name.GetHashCode() ^ Description.GetHashCode();
}
