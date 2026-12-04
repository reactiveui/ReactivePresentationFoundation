// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Reads and sets the internal counters of the flow document layout and pagination that the tests of the shared layout and of the slices observe.</summary>
internal static class FlowInternals
{
    /// <summary>The flags that find a member whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>Gets the number of document layouts that text boxes built on the current thread.</summary>
    internal static long LayoutBuildCount => (long)typeof(RichTextBox).GetProperty(nameof(LayoutBuildCount), AnyMember)!.GetValue(null)!;

    /// <summary>Sets the length of the slices that asynchronous requests of a flow document paginator run.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <param name="budget">The length of a slice.</param>
    internal static void SetSliceBudget(DocumentPaginator paginator, TimeSpan budget) =>
        paginator.GetType().GetProperty("SliceBudget", AnyMember)!.SetValue(paginator, budget);

    /// <summary>Gets the number of slices that asynchronous requests of a flow document paginator ran.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>The number of slices.</returns>
    internal static int GetSliceCount(DocumentPaginator paginator) => (int)paginator.GetType().GetProperty("SliceCount", AnyMember)!.GetValue(paginator)!;
}
