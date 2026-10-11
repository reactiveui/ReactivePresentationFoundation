// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Xps.Packaging;

namespace System.Windows.Xps.Serialization;

/// <summary>Holds the one resource of a kind a packaging policy has open, and counts how often its stream was acquired.</summary>
/// <typeparam name="TResource">The kind of resource.</typeparam>
internal sealed class XpsResourceSlot<TResource>
    where TResource : XpsResource
{
    /// <summary>Stores the open resource.</summary>
    private TResource? _resource;

    /// <summary>Stores the stream of the open resource.</summary>
    private XpsResourceStream? _stream;

    /// <summary>Stores how often the stream was acquired and not yet released.</summary>
    private int _references;

    /// <summary>Gets a value indicating whether a resource is open.</summary>
    internal bool IsOpen => _references > 0;

    /// <summary>Acquires the stream of the open resource, adding the resource first when none is open.</summary>
    /// <typeparam name="TState">The type of the state the factory needs.</typeparam>
    /// <param name="state">The state the factory needs.</param>
    /// <param name="add">Adds the resource to the page that is being written.</param>
    /// <returns>The stream, or null when the resource could not be added.</returns>
    internal XpsResourceStream? Acquire<TState>(TState state, Func<TState, TResource?> add)
    {
        if (_references == 0)
        {
            _resource = add(state);
            if (_resource is not null)
            {
                _stream = new(_resource.GetStream(), _resource.Uri);
            }
        }

        _references++;
        return _stream;
    }

    /// <summary>Releases the stream once.</summary>
    /// <returns>The resource to commit when this was the last release; otherwise null.</returns>
    /// <exception cref="XpsSerializationException">No resource is open.</exception>
    internal TResource? Release()
    {
        if (_resource is not { } resource || _references <= 0)
        {
            throw new XpsSerializationException(XpsSerializationMessages.CannotReleaseXmlWriter);
        }

        _references--;
        if (_references != 0)
        {
            return null;
        }

        _stream?.Initialize();
        _stream = null;
        _resource = null;
        return resource;
    }
}
