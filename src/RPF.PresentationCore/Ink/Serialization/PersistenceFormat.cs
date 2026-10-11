// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/SerializationFlags.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Names the formats that an ink stream can be stored in.</summary>
internal enum PersistenceFormat
{
    /// <summary>The Ink Serialized Format.</summary>
    InkSerializedFormat = 0,

    /// <summary>A GIF image that holds the Ink Serialized Format in a comment.</summary>
    Gif = 1,
}
