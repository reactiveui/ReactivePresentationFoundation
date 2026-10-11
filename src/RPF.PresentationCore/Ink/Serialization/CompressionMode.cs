// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/SerializationFlags.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Tells whether the packet data of an ink stream is compressed.</summary>
internal enum CompressionMode
{
    /// <summary>The data is compressed.</summary>
    Compressed = 0,

    /// <summary>The data is not compressed.</summary>
    NoCompression = 2,
}
