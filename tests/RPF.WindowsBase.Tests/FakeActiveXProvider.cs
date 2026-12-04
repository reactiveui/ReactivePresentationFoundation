// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.WindowsBase.Tests;

/// <summary>A provider that hands out a fake control and keeps the owner the host passed.</summary>
internal sealed class FakeActiveXProvider : IActiveXControlProvider, IDisposable
{
    /// <summary>Gets the control that is handed out.</summary>
    internal FakeActiveXControl Control { get; } = new();

    /// <summary>Gets the class that was asked for last.</summary>
    internal Guid LastClass { get; private set; }

    /// <summary>Gets the owner the host passed last.</summary>
    internal IActiveXControlOwner? Owner { get; private set; }

    /// <summary>Gets the number of controls that were created.</summary>
    internal int CreateCount { get; private set; }

    /// <inheritdoc/>
    public void Dispose() => Control.Dispose();

    /// <inheritdoc/>
    public IActiveXControl CreateControl(Guid clsid, IActiveXControlOwner owner)
    {
        LastClass = clsid;
        Owner = owner;
        CreateCount++;
        return Control;
    }
}
