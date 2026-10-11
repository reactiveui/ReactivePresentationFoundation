// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides i presentation host factory behavior.</summary>
public interface IPresentationHostFactory
{
    /// <summary>Performs the create operation.</summary>
    /// <param name = "window">The window value.</param>
    /// <returns>The operation result.</returns>
    IWindowHost Create(System.Windows.Window window);
}
