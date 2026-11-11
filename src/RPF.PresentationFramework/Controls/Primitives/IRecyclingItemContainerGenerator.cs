// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
// Adapted from dotnet/wpf IRecyclingItemContainerGenerator.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Extends <see cref="IItemContainerGenerator"/> with container recycling.</summary>
public interface IRecyclingItemContainerGenerator : IItemContainerGenerator
{
    /// <summary>Recycles realized containers for later reuse.</summary>
    /// <param name="position">The position of the first container.</param>
    /// <param name="count">The number of containers.</param>
    void Recycle(GeneratorPosition position, int count);
}
