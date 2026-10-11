// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>Creates the spell checker of a text control over <c>NSSpellChecker</c>.</summary>
internal sealed class MacSpellCheckBackendFactory : ISpellCheckBackendFactory
{
    /// <inheritdoc/>
    public ISpellCheckBackend? Create() => new MacSpellCheckBackend(new MacNativeSpellChecker());
}
