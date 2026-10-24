// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Projects current modifiers without inventing raw local assignments or replacing expressions.</summary>
public partial class DependencyObject
{
    /// <summary>Finds accepted current entries that affect public local projection.</summary>
    /// <param name="storage">The actual promoted local storage.</param>
    /// <returns>Whether current projection owns any entry.</returns>
    private bool HasProjectedCurrentLocals(CurrentValueStorage storage)
    {
        foreach (var property in storage.CurrentValues.Keys)
        {
            if (ReadCurrentValueModifier(property) is { Coerced: null })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Snapshots raw identities and current-only keys before invoking any live provider.</summary>
    /// <param name="storage">The original local and modifier storage.</param>
    /// <returns>The independent public enumeration.</returns>
    private LocalValueEnumerator CaptureCurrentLocalValues(CurrentValueStorage storage)
    {
        var locals = new KeyValuePair<DependencyProperty, object?>[storage.Count];
        ((ICollection<KeyValuePair<DependencyProperty, object?>>)storage).CopyTo(locals, 0);
        var currentOnly = new List<DependencyProperty>();
        foreach (var property in storage.CurrentValues.Keys)
        {
            if (!storage.ContainsKey(property) && ReadCurrentValueModifier(property) is { Coerced: null })
            {
                currentOnly.Add(property);
            }
        }

        var entries = new LocalValueEntry[locals.Length + currentOnly.Count];
        var count = 0;
        foreach (var pair in locals)
        {
            AppendLocalValueEntry(entries, pair, ref count);
        }

        foreach (var property in currentOnly)
        {
            var value = ProjectDeferredLocalValue(property, DependencyProperty.UnsetValue);
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                entries[count] = new(property, value);
                count++;
            }
        }

        if (count != entries.Length)
        {
            Array.Resize(ref entries, count);
        }

        return new(entries);
    }
}
