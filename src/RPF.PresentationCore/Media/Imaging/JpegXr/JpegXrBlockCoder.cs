// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/segenc.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the adaptive codes and the stream a block of run and level pairs is written with.</summary>
/// <param name="Codes">The adaptive codes.</param>
/// <param name="Offset">The first code of the band.</param>
/// <param name="Chroma">Whether the block is a chroma block.</param>
/// <param name="Writer">The stream.</param>
internal readonly record struct JpegXrBlockCoder(JpegXrAdaptiveHuffman[] Codes, int Offset, bool Chroma, JpegXrBitWriter Writer);
