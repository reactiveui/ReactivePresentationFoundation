// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ViewportDesktopProbe;

/// <summary>Retains the exact native host returned by the registered bootstrap factory.</summary>
/// <param name="inner">The real bootstrap factory.</param>
internal sealed class RetainingHostFactory(IPresentationHostFactory inner) : IPresentationHostFactory
{
    /// <summary>Gets the actual native host, without decorating the window host itself.</summary>
    internal PlatformWpfWindow? Host { get; private set; }

    /// <summary>Creates the genuine bootstrap host and records its public diagnostics.</summary>
    /// <param name="window">The real framework window.</param>
    /// <returns>The unmodified native host.</returns>
    public IWindowHost Create(Window window)
    {
        var host = inner.Create(window);
        Host = host as PlatformWpfWindow ?? throw new InvalidOperationException("Bootstrap did not create a PlatformWpfWindow.");
        return host;
    }
}
