// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optional capability for querying a window host's native activation state.</summary>
/// <remarks>Read this property on the host's owner thread. It reports the latest state processed by the backend.</remarks>
public interface IActiveWindowHost : IWindowHost
{
    /// <summary>Gets whether the native window is currently active.</summary>
    bool IsActive { get; }
}
