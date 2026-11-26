// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Creates a local text scope for editor append operations.</summary>
public partial class TextPointer
{
    /// <summary>Retains a containing run or creates one at the current inline boundary.</summary>
    /// <returns>The insertion position inside the retained or new run.</returns>
    internal TextPointer EnsureEditorTextScope()
    {
        if (Parent is Run)
        {
            return this;
        }

        var boundary = GetEditingBoundary();
        Run run = new();
        boundary.Inlines.Insert(boundary.Index, run);
        return run.ContentStart;
    }
}
