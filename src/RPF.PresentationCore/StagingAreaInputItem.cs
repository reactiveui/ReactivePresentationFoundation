// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Holds one input event while it moves through the input pipeline, together with its staged data.</summary>
public class StagingAreaInputItem
{
    /// <summary>Stores the data attached to this item by key.</summary>
    private readonly Dictionary<object, object> _data = [];

    /// <summary>Initializes a new instance of the <see cref="StagingAreaInputItem"/> class.</summary>
    /// <param name="input">The input event that is staged.</param>
    internal StagingAreaInputItem(InputEventArgs input)
    {
        Input = input;
    }

    /// <summary>Gets the input event that is staged.</summary>
    public InputEventArgs Input { get; }

    /// <summary>Gets the keys that have data stored.</summary>
    internal IEnumerable<object> DataKeys => _data.Keys;

    /// <summary>Gets the data stored under a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The stored value, or null when nothing is stored under the key.</returns>
    public object GetData(object key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _data.TryGetValue(key, out var value) ? value : null;
    }

    /// <summary>Stores data under a key, replacing any previous value.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value, or null to remove the key.</param>
    public void SetData(object key, object value)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (value is null)
        {
            _ = _data.Remove(key);
            return;
        }

        _data[key] = value;
    }
}

#nullable restore annotations
