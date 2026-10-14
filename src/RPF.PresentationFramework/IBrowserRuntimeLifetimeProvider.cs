// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Exposes an initialized backend's shared owner-thread runtime.</summary>
public interface IBrowserRuntimeLifetimeProvider
{
    /// <summary>Gets the runtime without retaining the backend or its view.</summary>
    IBrowserRuntimeLifetime RuntimeLifetime { get; }
}
