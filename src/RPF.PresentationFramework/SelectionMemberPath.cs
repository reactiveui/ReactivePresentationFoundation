// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;

namespace System.Windows.Controls.Primitives;

/// <summary>Reads the CLR and dictionary paths used by selection and display projections.</summary>
internal static class SelectionMemberPath
{
    /// <summary>Reads a dotted member path from an item.</summary>
    /// <param name="item">The source item.</param>
    /// <param name="path">The member path.</param>
    /// <returns>The projected value, or null when a component is missing.</returns>
    internal static object? Read(object? item, string path)
    {
        foreach (var member in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (item is null)
            {
                return null;
            }

            item = item is IDictionary dictionary ? dictionary[member] : RPF.RuntimeTypeRegistry.GetPublicProperty(item.GetType(), member)?.GetValue(item);
        }

        return item;
    }
}
