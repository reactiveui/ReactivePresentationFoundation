// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.WindowsBase.Tests;

/// <summary>Installs a provider for the duration of a scenario and restores the previous one.</summary>
internal sealed class ActiveXProviderScope : IDisposable
{
    /// <summary>The provider that was registered before.</summary>
    private readonly IActiveXControlProvider? _previous;

    /// <summary>Initializes a new instance of the <see cref="ActiveXProviderScope"/> class.</summary>
    /// <param name="provider">The provider to register, or null for none.</param>
    internal ActiveXProviderScope(IActiveXControlProvider? provider)
    {
        _previous = ActiveXControls.Provider;
        ActiveXControls.Provider = provider;
    }

    /// <summary>Restores the previous provider.</summary>
    public void Dispose() => ActiveXControls.Provider = _previous;
}
