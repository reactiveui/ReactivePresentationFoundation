// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/IO/Packaging/CompoundFile/VersionPair.cs.
namespace System.IO.Packaging;

/// <summary>A major and minor version number.</summary>
/// <param name="Major">The major number.</param>
/// <param name="Minor">The minor number.</param>
internal readonly record struct CompoundFileVersionPair(short Major, short Minor) : IComparable<CompoundFileVersionPair>
{
    /// <summary>Tells whether the left version is older than the right one.</summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns>Whether the left version is older.</returns>
    public static bool operator <(CompoundFileVersionPair left, CompoundFileVersionPair right) => left.CompareTo(right) < 0;

    /// <summary>Tells whether the left version is newer than the right one.</summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns>Whether the left version is newer.</returns>
    public static bool operator >(CompoundFileVersionPair left, CompoundFileVersionPair right) => left.CompareTo(right) > 0;

    /// <summary>Tells whether the left version is the same as or older than the right one.</summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns>Whether the left version is not newer.</returns>
    public static bool operator <=(CompoundFileVersionPair left, CompoundFileVersionPair right) => left.CompareTo(right) <= 0;

    /// <summary>Tells whether the left version is the same as or newer than the right one.</summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns>Whether the left version is not older.</returns>
    public static bool operator >=(CompoundFileVersionPair left, CompoundFileVersionPair right) => left.CompareTo(right) >= 0;

    /// <summary>Compares two versions, the major number first.</summary>
    /// <param name="other">The other version.</param>
    /// <returns>A negative number when this version is older, zero when equal, a positive number when newer.</returns>
    public int CompareTo(CompoundFileVersionPair other) => Major != other.Major ? Major.CompareTo(other.Major) : Minor.CompareTo(other.Minor);

    /// <summary>Formats the version as major.minor.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => $"{Major}.{Minor}";
}
