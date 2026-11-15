// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/IContainsStarLayoutManager.cs.
namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Implemented by star layout providers that remember the manager they registered with.</summary>
internal interface IContainsStarLayoutManager
{
    /// <summary>Gets or sets the manager the provider is registered with, or null.</summary>
    ISupportStarLayout StarLayoutManager { get; set; }
}
