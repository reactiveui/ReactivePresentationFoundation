// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/StrokeDescriptor.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Lists the tags that describe the values that are stored for every point of a stroke.</summary>
internal sealed class StrokeDescriptor
{
    /// <summary>Gets or sets the number of bytes that the tags take when they are written.</summary>
    internal uint Size { get; set; }

    /// <summary>Gets the tags of the descriptor, in order.</summary>
    internal List<uint> Template { get; } = [];

    /// <summary>Reports whether another descriptor lists the same tags in the same order.</summary>
    /// <param name="strd">The descriptor to compare with.</param>
    /// <returns>Whether the tags are equal.</returns>
    internal bool IsEqual(StrokeDescriptor strd)
    {
        if (Template.Count != strd.Template.Count)
        {
            return false;
        }

        for (var index = 0; index < Template.Count; index++)
        {
            if (Template[index] != strd.Template[index])
            {
                return false;
            }
        }

        return true;
    }
}
