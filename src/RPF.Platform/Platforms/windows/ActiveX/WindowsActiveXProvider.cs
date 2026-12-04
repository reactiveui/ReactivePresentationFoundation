// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>Creates ActiveX controls through COM and serves them with an OLE in-place site.</summary>
internal sealed class WindowsActiveXProvider : IActiveXControlProvider
{
    /// <summary>The services the controls need from the operating system.</summary>
    private readonly IActiveXOleApi _api;

    /// <summary>Initializes a new instance of the <see cref="WindowsActiveXProvider"/> class.</summary>
    /// <param name="api">The services the controls need from the operating system.</param>
    internal WindowsActiveXProvider(IActiveXOleApi api) => _api = api;

    /// <inheritdoc/>
    public IActiveXControl CreateControl(Guid clsid, IActiveXControlOwner owner) => new ActiveXNativeControl(_api, clsid, owner);

    /// <summary>Registers a provider over the Win32 services for <see cref="ActiveXControls.Provider"/>.</summary>
    internal static void Install() => ActiveXControls.Provider = new WindowsActiveXProvider(Win32ActiveXOleApi.Instance);
}
