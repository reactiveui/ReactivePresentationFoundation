// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Draws an image into a rectangle.</summary>
/// <param name="ImageSource">The image source.</param>
/// <param name="Rect">The destination rectangle.</param>
public sealed record ImageDrawCommand(ImageSource ImageSource, Rect Rect) : DrawCommand;
