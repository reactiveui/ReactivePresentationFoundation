// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/GorillaCodec.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Tells how the Gorilla codec reads the units of a property byte array.</summary>
internal enum GorillaEncodingType
{
    /// <summary>The array holds single bytes.</summary>
    Byte = 0,

    /// <summary>The array holds 16-bit numbers.</summary>
    Short,

    /// <summary>The array holds 32-bit numbers.</summary>
    Int,
}
