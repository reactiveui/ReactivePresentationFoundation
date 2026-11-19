// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

/// <summary>Identifies an automation property or event by a numeric identifier and a programmatic name.</summary>
public class AutomationIdentifier : IComparable
{
    /// <summary>Stores the numeric identifier.</summary>
    private readonly int _id;

    /// <summary>Stores the programmatic name.</summary>
    private readonly string _programmaticName;

    /// <summary>Initializes a new instance of the <see cref="AutomationIdentifier"/> class.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <param name="programmaticName">The programmatic name.</param>
    internal AutomationIdentifier(int id, string programmaticName)
    {
        _id = id;
        _programmaticName = programmaticName;
    }

    /// <summary>Gets the numeric identifier.</summary>
    public int Id => _id;

    /// <summary>Gets the programmatic name.</summary>
    public string ProgrammaticName => _programmaticName;

    /// <summary>Compares this identifier with another object using their hash codes.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>A negative, zero or positive comparison result.</returns>
    [SuppressMessage("StyleSharp", "SST2492", Justification = "WPF implements IComparable and throws for a null comparison target.")]
    public int CompareTo(object? obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return unchecked(GetHashCode() - obj.GetHashCode());
    }

    /// <summary>Determines whether another object is this identifier.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>True when the identifiers are equal.</returns>
    public override bool Equals(object? obj) => ReferenceEquals(this, obj);

    /// <summary>Gets the identity-based hash code.</summary>
    /// <returns>The hash code.</returns>
    [SuppressMessage("Design", "SST1181", Justification = "WPF declares this public override and delegates to the object identity hash.")]
    [SuppressMessage("Design", "SST1447", Justification = "WPF explicitly uses object identity for automation identifier equality and hashing.")]
    public override int GetHashCode() => base.GetHashCode();
}
