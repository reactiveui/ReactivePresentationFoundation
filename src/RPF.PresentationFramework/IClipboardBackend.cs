// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Connects the clipboard API to an operating system transport.</summary>
public interface IClipboardBackend
{
    /// <summary>Reads a snapshot of the operating system clipboard.</summary>
    /// <returns>The available representations.</returns>
    IDataObject GetDataObject();

    /// <summary>Publishes all representations together.</summary>
    /// <param name="data">The representations.</param>
    /// <param name="copy">Whether persistence after process exit is required.</param>
    void SetDataObject(IDataObject data, bool copy);

    /// <summary>Clears the operating system clipboard.</summary>
    void Clear();
}
