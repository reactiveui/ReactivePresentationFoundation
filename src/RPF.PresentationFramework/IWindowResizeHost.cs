// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Allows a presentation host to accept changes to a window's requested outer size.</summary>
public interface IWindowResizeHost
{
    /// <summary>Requests a size, using NaN for an axis that must remain unchanged.</summary>
    /// <param name="width">The requested outer width, or NaN.</param>
    /// <param name="height">The requested outer height, or NaN.</param>
    void RequestSize(double width, double height);
}
