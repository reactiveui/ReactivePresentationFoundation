// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Defines the i support star layout contract.</summary>
public interface ISupportStarLayout
{
    /// <summary>Gets a value indicating whether is star layout pass applies.</summary>
    bool IsStarLayoutPass { get; }

    /// <summary>Performs the register star layout provider operation.</summary>
    /// <param name="starLayoutInfoProvider">The star layout info provider.</param>
    void RegisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider);

    /// <summary>Performs the unregister star layout provider operation.</summary>
    /// <param name="starLayoutInfoProvider">The star layout info provider.</param>
    void UnregisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider);
}
