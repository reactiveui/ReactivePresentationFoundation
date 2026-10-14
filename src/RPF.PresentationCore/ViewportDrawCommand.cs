// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Media;

/// <summary>Retains a live scene source and composition rectangle instead of a transient GPU or pixel pointer.</summary>
/// <param name="Source">The scene identity that prepares immutable native snapshots.</param>
/// <param name="Rect">The viewport rectangle in current drawing coordinates.</param>
/// <param name="Opacity">The opacity of the composed viewport surface.</param>
public sealed record ViewportDrawCommand(ViewportSceneSource Source, Rect Rect, double Opacity) : DrawCommand;
