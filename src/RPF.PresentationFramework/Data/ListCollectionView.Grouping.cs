// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Parity members for list collection views.</summary>
public partial class ListCollectionView
{
    /// <summary>Gets a value indicating whether the view is currently grouped.</summary>
    protected bool IsGrouping => Groups is not null;
}
