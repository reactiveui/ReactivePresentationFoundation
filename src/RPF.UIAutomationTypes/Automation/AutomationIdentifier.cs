// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>Compares this identifier with another object by numeric identifier.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>A negative, zero or positive comparison result.</returns>
    public int CompareTo(object? obj) => obj is AutomationIdentifier other ? _id.CompareTo(other._id) : 1;

    /// <summary>Determines whether another object is an identifier with the same numeric identifier.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>True when the identifiers are equal.</returns>
    public override bool Equals(object? obj) => obj is AutomationIdentifier other && _id == other._id;

    /// <summary>Gets a hash code based on the numeric identifier.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => _id;
}
