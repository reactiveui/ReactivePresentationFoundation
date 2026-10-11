// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Retains live drawing identity in drawing coordinates.</summary>
/// <param name="Drawing">The retained resource.</param>
public sealed record DrawingResourceDrawCommand(System.Windows.Media.Drawing Drawing) : System.Windows.Media.DrawCommand;
