// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A clipboard that keeps the published data object in memory.</summary>
internal sealed class InMemoryClipboardBackend : IClipboardBackend
{
    /// <summary>The published data.</summary>
    private IDataObject _data = new DataObject();

    /// <inheritdoc/>
    public IDataObject GetDataObject() => _data;

    /// <inheritdoc/>
    public void SetDataObject(IDataObject data, bool copy) => _data = data;

    /// <inheritdoc/>
    public void Clear() => _data = new DataObject();

    /// <summary>Installs a fresh in-memory clipboard.</summary>
    /// <returns>The installed backend.</returns>
    internal static InMemoryClipboardBackend Install()
    {
        InMemoryClipboardBackend backend = new();
        Clipboard.Backend = backend;
        return backend;
    }
}
