// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;

namespace System.Windows.Data;

/// <summary>Retains the selected indexer and matched arguments for one binding path step.</summary>
/// <param name="property">The selected CLR indexer.</param>
/// <param name="arguments">The matched arguments in parameter order.</param>
/// <param name="valueType">The declared value type or the array element type.</param>
/// <param name="usesList">Whether to use the bounds-checked IList getter.</param>
internal sealed class BindingIndexerAccessor(PropertyInfo? property, object?[] arguments, Type valueType, bool usesList)
{
    /// <summary>Holds the dynamic operations when CLR lookup found no matching indexer.</summary>
    private readonly BindingDynamicIndexer? _dynamicIndexer;

    /// <summary>Initializes a new instance of the <see cref="BindingIndexerAccessor"/> class for a dynamic indexer.</summary>
    /// <param name="dynamicIndexer">The dynamic operations for the argument count.</param>
    /// <param name="arguments">The matched arguments in parameter order.</param>
    internal BindingIndexerAccessor(BindingDynamicIndexer dynamicIndexer, object?[] arguments)
        : this(null, arguments, typeof(object), usesList: false)
    {
        _dynamicIndexer = dynamicIndexer;
    }

    /// <summary>Gets the exact CLR property selected for the indexer, if any.</summary>
    internal PropertyInfo? Property { get; } = property;

    /// <summary>Gets the arguments converted to the selected parameter types.</summary>
    internal object?[] Arguments { get; } = arguments;

    /// <summary>Gets the declared value type, including an array's element type.</summary>
    internal Type ValueType { get; } = valueType;

    /// <summary>Gets whether reads use the bounds-checked IList getter.</summary>
    internal bool UsesList { get; } = usesList;

    /// <summary>Reads the value, distinguishing a missing list position from a null element.</summary>
    /// <param name="owner">The current indexer owner.</param>
    /// <param name="value">The indexed value when available.</param>
    /// <returns>Whether the indexed value was available.</returns>
    internal bool TryGetValue(object owner, out object? value)
    {
        if (_dynamicIndexer is { } dynamicIndexer)
        {
            value = dynamicIndexer.GetValue(owner, Arguments);
            return true;
        }

        if (!UsesList)
        {
            value = Property!.GetValue(owner, BindingFlags.GetProperty, null, Arguments, CultureInfo.InvariantCulture);
            return true;
        }

        var list = (IList)owner;
        var index = (int)Arguments[0]!;
        if (index >= 0 && index < list.Count)
        {
            value = list[index];
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>Writes through the selected setter, including when reads use IList.</summary>
    /// <param name="owner">The current indexer owner.</param>
    /// <param name="value">The new indexed value.</param>
    internal void SetValue(object owner, object? value)
    {
        if (_dynamicIndexer is { } dynamicIndexer)
        {
            dynamicIndexer.SetValue(owner, Arguments, value);
            return;
        }

        Property!.SetValue(owner, value, BindingFlags.SetProperty, null, Arguments, CultureInfo.InvariantCulture);
    }
}
