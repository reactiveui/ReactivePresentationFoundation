// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Journals inline coalescence without replacing selected text.</summary>
public partial class FlowDocument
{
    /// <summary>Journals live positions before two existing character owners coalesce.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    internal void PrepareResetRunMerge(Run first, Run second)
    {
        var snapshot = GetSymbolSnapshot();
        foreach (var reference in _textPointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareResetRunMerge(snapshot, first, second);
            }
        }
    }
}
