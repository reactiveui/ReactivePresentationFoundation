// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable annotations

namespace System.ComponentModel;

/// <summary>Allows an implementing collection to create a view to its data.</summary>
public interface ICollectionViewFactory
{
    /// <summary>Creates a new view on this collection.</summary>
    /// <remarks>Normally called by the platform's view manager.</remarks>
    /// <returns>The collection view.</returns>
    ICollectionView CreateView();
}

#nullable restore annotations
