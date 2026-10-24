// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Inspects owned sources independently of the public current-value projection.</summary>
internal static class RawSourceTestExtensions
{
    /// <summary>Provides test-only raw ownership inspection for dependency objects.</summary>
    /// <param name="owner">The dependency object being inspected.</param>
    extension(DependencyObject owner)
    {
        /// <summary>Captures the retained raw sources through the existing internal diagnostic boundary.</summary>
        /// <returns>The owned layer values and current descendants.</returns>
        internal List<object?> CaptureRawSourceValues() =>
            (List<object?>)typeof(DependencyObject).GetMethod(nameof(CaptureRawSourceValues), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(owner, null)!;

        /// <summary>Reads an actual owned expression without using public local projection.</summary>
        /// <param name="property">The expression property.</param>
        /// <returns>The owned expression, if present.</returns>
        internal Expression? GetLocalExpression(DependencyProperty property) =>
            (Expression?)typeof(DependencyObject).GetMethod(nameof(GetLocalExpression), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(owner, [property]);
    }
}
