// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using System.Windows.Documents;
using System.Windows.Media;

namespace ResolverAnnotationConsumer;

/// <summary>Compiles unchanged against WPF and RPF with nullable warnings treated as errors.</summary>
public static class Consumer
{
    /// <summary>Passes nullable inputs to the reference API's legacy oblivious parameter contract.</summary>
    /// <param name="start">The start input.</param>
    /// <param name="end">The end input.</param>
    /// <param name="effect">The effect input.</param>
    /// <returns>The resolved targets.</returns>
    public static TextEffectTarget[] Resolve(TextPointer? start, TextPointer? end, TextEffect? effect) =>
        TextEffectResolver.Resolve(start, end, effect);
}
