// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Defines the i provide star layout info contract.</summary>
public interface IProvideStarLayoutInfo : IProvideStarLayoutInfoBase
{
    /// <summary>Gets the star layout combinations.</summary>
    IEnumerable<StarLayoutInfo> StarLayoutCombinations { get; }

    /// <summary>Responds to the star size allocation completed notification.</summary>
    void OnStarSizeAllocationCompleted();
}
