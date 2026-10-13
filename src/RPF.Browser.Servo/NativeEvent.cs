// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>The exact ABI v1 event packet.</summary>
/// <param name="Version">The ABI version.</param>
/// <param name="Kind">The packet kind.</param>
/// <param name="Status">The unchanged native status.</param>
/// <param name="Width">The frame width.</param>
/// <param name="Height">The frame height.</param>
/// <param name="Sequence">The frame sequence.</param>
/// <param name="ByteLength">The frame byte count.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativeEvent(uint Version, uint Kind, int Status, uint Width, uint Height, uint Sequence, ulong ByteLength);
