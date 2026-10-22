// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace RPF.Presentation;

/// <summary>Retains a paired legacy effect scope without altering rendered pixels.</summary>
/// <param name="Effect">The legacy effect resource, or null.</param>
/// <param name="EffectInput">The normalized legacy input resource.</param>
public sealed record EffectDrawCommand(BitmapEffect? Effect, BitmapEffectInput EffectInput) : DrawCommand;
