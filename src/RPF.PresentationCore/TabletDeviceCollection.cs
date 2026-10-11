// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Input;

/// <summary>Provides the tablet devices that are connected to the system.</summary>
public class TabletDeviceCollection : ICollection
{
    /// <summary>Stores the tablet devices in discovery order.</summary>
    private readonly List<TabletDevice> _devices = [];

    /// <summary>Gets the number of tablet devices.</summary>
    public int Count => _devices.Count;

    /// <summary>Gets a value indicating whether access is synchronized.</summary>
    public bool IsSynchronized => false;

    /// <summary>Gets an object that can be used to synchronize access.</summary>
    public object SyncRoot => ((ICollection)_devices).SyncRoot;

    /// <summary>Gets the tablet device at an index.</summary>
    /// <param name="index">The index of the device.</param>
    /// <returns>The tablet device.</returns>
    public TabletDevice this[int index] => _devices[index];

    /// <summary>Copies the tablet devices into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting index in the destination array.</param>
    public void CopyTo(TabletDevice[] array, int index) => _devices.CopyTo(array, index);

    /// <summary>Copies the tablet devices into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting index in the destination array.</param>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_devices).CopyTo(array, index);

    /// <summary>Returns an enumerator over the tablet devices.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator() => _devices.GetEnumerator();

    /// <summary>Adds a tablet device discovered by the platform.</summary>
    /// <param name="device">The device to add.</param>
    internal void Add(TabletDevice device) => _devices.Add(device);

    /// <summary>Removes a tablet device from the collection.</summary>
    /// <param name="device">The tablet device.</param>
    /// <returns>Whether the device was in the collection.</returns>
    internal bool Remove(TabletDevice device) => _devices.Remove(device);
}
