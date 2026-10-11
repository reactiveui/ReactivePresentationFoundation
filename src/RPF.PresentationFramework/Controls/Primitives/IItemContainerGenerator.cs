// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
// Adapted from dotnet/wpf IItemContainerGenerator.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Generates and maps the containers a panel displays for the items of an <see cref="ItemsControl"/>.</summary>
public interface IItemContainerGenerator
{
    /// <summary>Gets the generator that serves a panel.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The generator, or null when the panel is not an items host of this generator.</returns>
    ItemContainerGenerator? GetItemContainerGeneratorForPanel(Panel panel);

    /// <summary>Starts generating containers at a position.</summary>
    /// <param name="position">The start position.</param>
    /// <param name="direction">The generation direction.</param>
    /// <returns>A scope that ends generation when disposed.</returns>
    IDisposable StartAt(GeneratorPosition position, GeneratorDirection direction);

    /// <summary>Starts generating containers at a position.</summary>
    /// <param name="position">The start position.</param>
    /// <param name="direction">The generation direction.</param>
    /// <param name="allowStartAtRealizedItem">Whether generation may begin on an already realized item.</param>
    /// <returns>A scope that ends generation when disposed.</returns>
    IDisposable StartAt(GeneratorPosition position, GeneratorDirection direction, bool allowStartAtRealizedItem);

    /// <summary>Returns the container for the next item.</summary>
    /// <returns>The container, or null when there are no more items.</returns>
    DependencyObject? GenerateNext();

    /// <summary>Returns the container for the next item.</summary>
    /// <param name="isNewlyRealized">Whether the container was created by this call.</param>
    /// <returns>The container, or null when there are no more items.</returns>
    DependencyObject? GenerateNext(out bool isNewlyRealized);

    /// <summary>Prepares a generated container for display.</summary>
    /// <param name="container">The container.</param>
    void PrepareItemContainer(DependencyObject container);

    /// <summary>Releases every generated container.</summary>
    void RemoveAll();

    /// <summary>Releases realized containers.</summary>
    /// <param name="position">The position of the first container.</param>
    /// <param name="count">The number of containers.</param>
    void Remove(GeneratorPosition position, int count);

    /// <summary>Converts an item index into a generator position.</summary>
    /// <param name="itemIndex">The item index.</param>
    /// <returns>The generator position.</returns>
    GeneratorPosition GeneratorPositionFromIndex(int itemIndex);

    /// <summary>Converts a generator position into an item index.</summary>
    /// <param name="position">The generator position.</param>
    /// <returns>The item index.</returns>
    int IndexFromGeneratorPosition(GeneratorPosition position);
}
