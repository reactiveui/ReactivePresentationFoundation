// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Transfers existing characters during formatting coalescence.</summary>
public partial class Run
{
    /// <summary>Transfers existing trailing characters without publishing a second text edit.</summary>
    /// <param name="trailing">The adjoining physical text owner.</param>
    internal void MergeResetText(Run trailing)
    {
        _physicalText = string.Concat(_physicalText, trailing.PhysicalText);
        trailing._physicalText = string.Empty;
        InitializeEditingText();
    }
}
