// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Diagnostics;

/// <summary>Provides access to the Presentation trace sources and the per-object trace level.</summary>
public static partial class PresentationTraceSources
{
    /// <summary>Stores the attached TraceLevel value of each element by reference, without keeping the elements alive.</summary>
    private static class TraceLevelStore
    {
        /// <summary>Holds the trace level of each element that has one.</summary>
        private static readonly ConditionalWeakTable<object, StrongBox<PresentationTraceLevel>> _levels = new();

        /// <summary>Reads the attached TraceLevel value of the given element.</summary>
        /// <param name="element">The element to inspect; may be null.</param>
        /// <returns>The stored trace level, or None when the element has none.</returns>
        internal static PresentationTraceLevel GetTraceLevel(object? element) =>
            element is not null && _levels.TryGetValue(element, out StrongBox<PresentationTraceLevel>? level)
                ? level.Value
                : PresentationTraceLevel.None;

        /// <summary>Writes the attached TraceLevel value of the given element.</summary>
        /// <param name="element">The element to update; a null element is ignored.</param>
        /// <param name="traceLevel">The trace level; None removes the stored value.</param>
        internal static void SetTraceLevel(object? element, PresentationTraceLevel traceLevel)
        {
            if (element is null)
            {
                return;
            }

            if (traceLevel > PresentationTraceLevel.None)
            {
                _levels.AddOrUpdate(element, new(traceLevel));
            }
            else
            {
                _ = _levels.Remove(element);
            }
        }
    }
}
