// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Renders a child visual inside the active drawing state.</summary>
/// <param name = "Visual">The child visual.</param>
public sealed record VisualDrawCommand(Visual Visual) : DrawCommand;
