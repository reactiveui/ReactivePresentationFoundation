// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/Codec.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Turns a series of numbers into the differences of their differences, and back.</summary>
internal sealed class DeltaDelta
{
    /// <summary>Stores the previous number.</summary>
    private long _previous1;

    /// <summary>Stores the number before the previous number.</summary>
    private long _previous2;

    /// <summary>Transforms the next number of the series.</summary>
    /// <param name="data">The number.</param>
    /// <param name="transformedLow">Receives the low 32 bits of the transformed number.</param>
    /// <param name="extra">Receives the bits above 32 and the sign, or zero when the transform fits in 32 bits.</param>
    internal void Transform(int data, out int transformedLow, out int extra)
    {
        var transformed = data + _previous2 - (_previous1 << 1);
        _previous2 = _previous1;
        _previous1 = data;
        var absolute = IsfMath.AbsNoThrow(transformed);
        if (int.MaxValue >= absolute)
        {
            extra = 0;
            transformedLow = (int)transformed;
            return;
        }

        extra = (int)(absolute >> IsfNative.BitsPerInt);
        extra = (extra << 1) | (transformed < 0 ? 1 : 0);
        transformedLow = unchecked((int)(uint.MaxValue & absolute));
    }

    /// <summary>Forgets the numbers seen so far.</summary>
    internal void ResetState()
    {
        _previous1 = 0;
        _previous2 = 0;
    }

    /// <summary>Restores the next number of the series.</summary>
    /// <param name="transformedLow">The low 32 bits of the transformed number.</param>
    /// <param name="extra">The bits above 32 and the sign, or zero.</param>
    /// <returns>The original number.</returns>
    internal int InverseTransform(int transformedLow, int extra)
    {
        long transformed;
        if (extra != 0)
        {
            var negative = (extra & 0x01) != 0;
            transformed = (((long)extra >> 1) << IsfNative.BitsPerInt) | (uint)transformedLow;
            transformed = negative ? -transformed : transformed;
        }
        else
        {
            transformed = transformedLow;
        }

        var original = transformed - _previous2 + (_previous1 << 1);
        _previous2 = _previous1;
        _previous1 = original;
        return unchecked((int)original);
    }
}
