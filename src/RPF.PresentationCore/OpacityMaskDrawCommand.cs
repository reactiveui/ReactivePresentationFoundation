// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Retains one alpha mask scope over composited child content.</summary>
/// <param name="OpacityMask">The live brush, or null for identity.</param>
public sealed record OpacityMaskDrawCommand(Brush? OpacityMask) : DrawCommand;
