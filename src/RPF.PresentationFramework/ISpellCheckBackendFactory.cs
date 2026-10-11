// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Creates the platform spell checker of a text control.</summary>
public interface ISpellCheckBackendFactory
{
    /// <summary>Creates a spell checker for one text control.</summary>
    /// <returns>The backend, or null when the platform offers no spell checking service at the moment.</returns>
    ISpellCheckBackend? Create();
}
