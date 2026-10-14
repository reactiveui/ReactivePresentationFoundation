// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Selects an optional desktop viewport backend without coupling scene objects to a GPU runtime.</summary>
public static class ViewportServices
{
    /// <summary>Stores provider for the retained viewport.</summary>
    private static IViewportFrameProvider? _provider;

    /// <summary>Gets or sets the backend used when a desktop renderer has no explicit provider.</summary>
    public static IViewportFrameProvider? Provider
    {
        get => Volatile.Read(ref _provider);
        set => Volatile.Write(ref _provider, value);
    }
}
