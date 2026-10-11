// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Exposes the shared runtime independently of the native view.</summary>
public sealed partial class ServoBrowserBackend : RPF.Presentation.IBrowserRuntimeLifetimeProvider
{
    /// <summary>The lightweight owner-thread runtime, created only with an initialized backend.</summary>
    private readonly ServoThreadRuntime _runtimeLifetime = new();

    /// <inheritdoc/>
    public RPF.Presentation.IBrowserRuntimeLifetime RuntimeLifetime => _runtimeLifetime;
}
