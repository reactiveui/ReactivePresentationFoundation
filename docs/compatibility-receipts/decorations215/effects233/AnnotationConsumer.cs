// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using System.Windows.Media;

/// <summary>Compiles unchanged WPF-style consumers with nullable warnings treated as errors.</summary>
public static class AnnotationConsumer
{
    public static Transform ReadTransform(TextEffect effect) => effect.Transform;

    public static Geometry ReadClip(TextEffect effect) => effect.Clip;

    public static Brush ReadForeground(TextEffect effect) => effect.Foreground;
}
