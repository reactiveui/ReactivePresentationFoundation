// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGroupSizeDefinitionBaseCollection.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A collection of the sizes a ribbon group can take, from the largest to the smallest.</summary>
public class RibbonGroupSizeDefinitionBaseCollection : FreezableCollection<RibbonGroupSizeDefinitionBase>
{
    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RibbonGroupSizeDefinitionBaseCollection();
}
