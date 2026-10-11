// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Creates an independently owned browser view on the calling UI thread.</summary>
public interface IBrowserBackendFactory
{
    /// <summary>Creates a view with independent navigation, document, and focus state.</summary>
    /// <returns>The view owned by its browser frontend.</returns>
    IBrowserBackend CreateBackend();
}
