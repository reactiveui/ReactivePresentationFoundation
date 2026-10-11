// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Windows;

/// <summary>Exposes the retained property values to the XAML writer.</summary>
public partial class FrameworkElementFactory
{
    /// <summary>Gets the retained property values in the order they were set, with resource references as dynamic resources.</summary>
    /// <returns>The properties and their values.</returns>
    internal List<KeyValuePair<DependencyProperty, object>> GetSerializableValues()
    {
        lock (_synchronized)
        {
            var result = new List<KeyValuePair<DependencyProperty, object>>(_values.Count);
            foreach (var pair in _values)
            {
                object value = pair.Value.IsResource ? new DynamicResourceExtension(pair.Value.Value) : pair.Value.Value;
                result.Add(new(pair.Key, value));
            }

            return result;
        }
    }
}
