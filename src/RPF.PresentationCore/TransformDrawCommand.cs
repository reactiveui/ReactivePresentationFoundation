// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Retains a transformation scope, including a null identity scope, optionally carrying guidelines.</summary>
/// <param name="Transform">The live transformation resource.</param>
/// <param name="Guidelines">The guideline set pushed by this scope, or null.</param>
public sealed record TransformDrawCommand(Transform? Transform, GuidelineSet? Guidelines = null) : DrawCommand;
