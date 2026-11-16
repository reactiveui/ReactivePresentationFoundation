// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/TransformDescriptor.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds one transform of an ink stream, in the form that the stream stores it.</summary>
internal sealed class TransformDescriptor
{
    /// <summary>The number of values of a general transform.</summary>
    private const int MaximumValueCount = 6;

    /// <summary>Gets or sets the tag that tells the kind of the transform.</summary>
    internal uint Tag { get; set; }

    /// <summary>Gets or sets the number of values that the transform uses.</summary>
    internal uint Size { get; set; }

    /// <summary>Gets the values of the transform.</summary>
    internal double[] Transform { get; } = new double[MaximumValueCount];

    /// <summary>Reports whether another descriptor holds the same kind of transform with nearly equal values.</summary>
    /// <param name="that">The descriptor to compare with.</param>
    /// <returns>Whether the transforms are equal.</returns>
    internal bool Compare(TransformDescriptor that)
    {
        if (that.Tag != Tag || that.Size != Size)
        {
            return false;
        }

        for (var index = 0; index < Size; index++)
        {
            if (!IsfMath.AreClose(that.Transform[index], Transform[index]))
            {
                return false;
            }
        }

        return true;
    }
}
