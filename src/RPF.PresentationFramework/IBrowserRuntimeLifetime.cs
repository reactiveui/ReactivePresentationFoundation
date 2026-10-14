// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Completes a shared runtime after its application has released every view.</summary>
public interface IBrowserRuntimeLifetime
{
    /// <summary>Gets the shared runtime identity within its presentation dispatcher.</summary>
    object Identity { get; }

    /// <summary>Shuts down the runtime on its owner thread after successful view cleanup.</summary>
    void Shutdown();
}
