// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Projects current modifiers without inventing raw local assignments or replacing expressions.</summary>
public partial class DependencyObject
{
    /// <summary>Projects one immutable raw and modifier snapshot without consulting a concurrently published successor.</summary>
    /// <param name="property">The property.</param>
    /// <param name="locals">The captured immutable raw snapshot.</param>
    /// <returns>The selected local projection.</returns>
    private static object? ReadFrozenLocalValue(DependencyProperty property, Dictionary<DependencyProperty, object?>? locals)
    {
        var raw = TryGetLayerValue(locals, property, out var value) ? value : DependencyProperty.UnsetValue;
        if (locals is not CurrentValueStorage storage || ReadSnapshotCurrentValueModifier(property, storage) is not { } request)
        {
            return raw;
        }

        if (request.Coerced is { } coerced)
        {
            return ProjectFrozenCoercedLocal(property, raw, coerced);
        }

        if (request.Deferred?.Factory is not { } factory)
        {
            return request.Value;
        }

        var projected = factory();
        ValidateDeferredValueType(property, projected);
        ValidateChildAccess(projected);
        return projected;
    }

    /// <summary>Projects a captured physical coercion base without retiring or caching either snapshot.</summary>
    /// <param name="property">The property.</param>
    /// <param name="raw">The exact captured raw local slot.</param>
    /// <param name="coerced">The captured physical base owner.</param>
    /// <returns>The local raw identity or live accepted physical projection.</returns>
    private static object? ProjectFrozenCoercedLocal(DependencyProperty property, object? raw, CoercedCurrentValue coerced)
    {
        if (raw is Expression || ReferenceEquals(raw, DependencyProperty.UnsetValue) || coerced.BaseReference is null)
        {
            return raw;
        }

        var projected = coerced.BaseReference.Read();
        ValidateDeferredValueType(property, projected);
        ValidateChildAccess(projected);
        return projected;
    }

    /// <summary>Enumerates one immutable snapshot even when admitted completion publishes another snapshot during projection.</summary>
    /// <param name="locals">The exact captured immutable raw snapshot.</param>
    /// <returns>The independent local projection enumeration.</returns>
    private static LocalValueEnumerator CaptureFrozenLocalValues(Dictionary<DependencyProperty, object?>? locals)
    {
        if (locals is null)
        {
            return new([]);
        }

        var identities = new HashSet<DependencyProperty>(locals.Keys);
        AddFrozenCurrentIdentities(identities, locals as CurrentValueStorage);
        var entries = new List<LocalValueEntry>(identities.Count);
        foreach (var property in identities)
        {
            var value = ReadFrozenLocalValue(property, locals);
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                entries.Add(new(property, value));
            }
        }

        return new([.. entries]);
    }

    /// <summary>Includes only genuine current inputs owned by the captured immutable snapshot.</summary>
    /// <param name="identities">The snapshot enumeration identities.</param>
    /// <param name="storage">The captured current storage.</param>
    private static void AddFrozenCurrentIdentities(HashSet<DependencyProperty> identities, CurrentValueStorage? storage)
    {
        if (storage is null)
        {
            return;
        }

        foreach (var property in storage.CurrentValues.Keys)
        {
            if (ReadSnapshotCurrentValueModifier(property, storage) is { Coerced: null })
            {
                _ = identities.Add(property);
            }
        }
    }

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

    /// <summary>Finds a current value that changes how any stored local assignment is read, as <see cref="ProjectCurrentLocalValue"/> reads it.</summary>
    /// <param name="storage">The promoted local storage.</param>
    /// <param name="excluded">A property whose modifier is ignored, or null.</param>
    /// <returns>Whether any other property has an active current value modifier other than an accepted coerced value without a base of its own.</returns>
    private bool HasCurrentValueModifiers(CurrentValueStorage storage, DependencyProperty? excluded)
    {
        foreach (var property in storage.CurrentValues.Keys)
        {
            if (!ReferenceEquals(property, excluded) && ReadCurrentValueModifier(property) is { } modifier && modifier.Coerced is not { BaseReference: null })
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

    /// <summary>Snapshots external binding identities and current-only properties before any deferred provider executes.</summary>
    /// <param name="expressions">The callback-free expression snapshot.</param>
    /// <returns>The independent projected local enumeration.</returns>
    private LocalValueEnumerator CaptureProjectedLocalValues(Dictionary<DependencyProperty, Expression> expressions)
    {
        Dictionary<DependencyProperty, object?> locals = _localValues is { } raw ? new(raw) : [];
        foreach (var pair in expressions)
        {
            locals[pair.Key] = pair.Value;
        }

        if (_localValues is CurrentValueStorage storage)
        {
            foreach (var property in storage.CurrentValues.Keys)
            {
                if (!locals.ContainsKey(property) && ReadCurrentValueModifier(property) is { Coerced: null })
                {
                    locals[property] = DependencyProperty.UnsetValue;
                }
            }
        }

        var entries = new LocalValueEntry[locals.Count];
        var count = 0;
        foreach (var pair in locals)
        {
            var value = ProjectDeferredLocalValue(pair.Key, pair.Value);
            if (ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                continue;
            }

            entries[count] = new(pair.Key, value);
            count++;
        }

        if (count != entries.Length)
        {
            Array.Resize(ref entries, count);
        }

        return new(entries);
    }
}
