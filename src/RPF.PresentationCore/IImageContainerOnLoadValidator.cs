// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>An additive host capability for validating image metadata when a decoder loads a container.</summary>
public interface IImageContainerOnLoadValidator
{
    /// <summary>Validates the encoded container before an OnLoad decoder is returned.</summary>
    /// <param name="encodedBytes">The complete encoded image.</param>
    void ValidateOnLoad(ReadOnlySpan<byte> encodedBytes);
}
