// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Windows.Spelling;

/// <summary>Creates the spell checker of a text control over the Windows spell checking service.</summary>
internal sealed class WindowsSpellCheckBackendFactory : ISpellCheckBackendFactory
{
    /// <inheritdoc/>
    public ISpellCheckBackend? Create()
    {
        var factory = WindowsComSpellCheckerFactory.TryCreate();
        return factory is null ? null : new WindowsSpellCheckBackend(factory, Path.GetTempPath());
    }
}
