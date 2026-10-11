// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml;

/// <summary>Holds the version header and the records of a BAML stream.</summary>
internal sealed class BamlDocument
{
    /// <summary>The number of version fields in the header: a major and a minor number for the reader, updater and writer.</summary>
    internal const int VersionFieldCount = 6;

    /// <summary>The number of version fields that make a pair of a major and a minor number.</summary>
    internal const int PairSize = 2;

    /// <summary>The major version of the format.</summary>
    internal const ushort MajorVersion = 0;

    /// <summary>The minor version of the format.</summary>
    internal const ushort MinorVersion = 96;

    /// <summary>Initializes a new instance of the <see cref="BamlDocument"/> class.</summary>
    /// <param name="version">The version header fields.</param>
    /// <param name="records">The records in stream order.</param>
    internal BamlDocument(ushort[] version, List<BamlRecord> records)
    {
        Version = version;
        Records = records;
    }

    /// <summary>Gets the version header fields.</summary>
    internal ushort[] Version { get; }

    /// <summary>Gets the records in stream order.</summary>
    internal List<BamlRecord> Records { get; }

    /// <summary>Creates the version header of the current format.</summary>
    /// <returns>The version header fields.</returns>
    internal static ushort[] CreateVersion()
    {
        var version = new ushort[VersionFieldCount];
        for (var index = 0; index < VersionFieldCount; index += PairSize)
        {
            version[index] = MajorVersion;
            version[index + 1] = MinorVersion;
        }

        return version;
    }
}
