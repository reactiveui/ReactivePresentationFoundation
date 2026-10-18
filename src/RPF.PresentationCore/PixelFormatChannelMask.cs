// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 PixelFormat.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Describes the bit mask for a pixel format color channel.</summary>
[SuppressMessage("Performance", "PSH1005", Justification = "Pinned WPF PixelFormatChannelMask has object and static equality, without IEquatable or a typed instance overload.")]
[SuppressMessage("Design", "CA1066", Justification = "Pinned WPF public metadata declares no interfaces or typed instance Equals overload.")]
public struct PixelFormatChannelMask
{
    /// <summary>The original channel bytes retained by the internal constructor.</summary>
    [SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private array field.")]
    private byte[] _mask;

    /// <summary>Initializes a new instance of the <see cref="PixelFormatChannelMask"/> struct.</summary>
    /// <param name="mask">The channel bytes.</param>
    internal PixelFormatChannelMask(byte[] mask)
    {
        Debug.Assert(mask is not null, "Channel mask bytes must not be null.");
        _mask = mask;
    }

    /// <summary>Gets a read-only copy of the channel bytes, or null for a default value.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF accessor has no IsReadOnlyAttribute.")]
    [SuppressMessage("Design", "SST2306", Justification = "Canonical WPF returns null for a default mask; an empty collection changes observable behavior.")]
    public IList<byte> Mask => _mask is not null ? new ReadOnlyCollection<byte>((byte[])_mask.Clone()) : null;

    /// <summary>Compares the bytes of two channel masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>Whether both masks contain the same bytes.</returns>
    public static bool operator ==(PixelFormatChannelMask left, PixelFormatChannelMask right) => Equals(left, right);

    /// <summary>Compares the bytes of two channel masks for inequality.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>Whether the masks differ.</returns>
    public static bool operator !=(PixelFormatChannelMask left, PixelFormatChannelMask right) => !Equals(left, right);

    /// <summary>Compares the bytes of two channel masks.</summary>
    /// <param name="left">The first mask.</param>
    /// <param name="right">The second mask.</param>
    /// <returns>Whether both masks contain the same bytes.</returns>
    public static bool Equals(PixelFormatChannelMask left, PixelFormatChannelMask right)
    {
        int leftLength = left._mask?.Length ?? 0;
        int rightLength = right._mask?.Length ?? 0;
        if (leftLength != rightLength)
        {
            return false;
        }

        for (int i = 0; i < leftLength; i++)
        {
            if (left._mask![i] != right._mask![i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares this mask with an object.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object is an equal channel mask.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF object equality has no IsReadOnlyAttribute.")]
    public override bool Equals(object obj) => obj is PixelFormatChannelMask other && this == other;

    /// <summary>Returns the canonical position-weighted hash of the channel bytes.</summary>
    /// <returns>The hash code.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF hash method has no IsReadOnlyAttribute.")]
    [SuppressMessage("Reliability", "SST1482", Justification = "Pinned WPF hashes the mutable retained byte array.")]
    public override int GetHashCode()
    {
        int hash = 0;
        if (_mask is not null)
        {
            for (int i = 0; i < _mask.Length; i++)
            {
                hash = unchecked(hash + (_mask[i] * 256 * i));
            }
        }

        return hash;
    }
}
