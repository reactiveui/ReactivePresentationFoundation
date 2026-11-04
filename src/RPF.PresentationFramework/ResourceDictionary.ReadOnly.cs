// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Windows;

/// <summary>Implements dictionary immutability and value sealing.</summary>
public partial class ResourceDictionary
{
    /// <summary>Seals a supported style definition or freezes a freezable value when possible.</summary>
    /// <param name="value">The resource value to seal.</param>
    private static void SealValue(object value)
    {
        if (value is Style style)
        {
            if (!style.IsSealed)
            {
                style.Seal();
            }

            return;
        }

        if (value is FrameworkTemplate template)
        {
            template.Seal();
            return;
        }

        if (value is not Freezable { IsFrozen: false } freezable || !freezable.CanFreeze)
        {
            return;
        }

        freezable.Freeze();
    }

    /// <summary>Rejects null or empty source URIs before changing dictionary state.</summary>
    /// <param name="source">The source URI to validate.</param>
    private static void ValidateSource([System.Diagnostics.CodeAnalysis.NotNull] Uri? source)
    {
        if (source is not null && !string.IsNullOrEmpty(source.OriginalString))
        {
            return;
        }

        string sourceDescription = source is null ? "''" : source.ToString();
        throw new ArgumentException($"ResourceDictionary LoadFrom operation failed with URI '{sourceDescription}'.");
    }

    /// <summary>Sets read-only state, seals local values, then propagates through current merged children.</summary>
    /// <param name="value">Whether the dictionary should reject local entry mutations.</param>
    /// <param name="activePath">The dictionaries in the current merged traversal path.</param>
    private void SetReadOnly(bool value, HashSet<ResourceDictionary> activePath)
    {
        if (!activePath.Add(this))
        {
            return;
        }

        try
        {
            SetReadOnlyCore(value, activePath);
        }
        finally
        {
            _ = activePath.Remove(this);
        }
    }

    /// <summary>Updates local state and each merged occurrence in source traversal order.</summary>
    /// <param name="value">The new read-only state.</param>
    /// <param name="activePath">The current merged traversal path.</param>
    private void SetReadOnlyCore(bool value, HashSet<ResourceDictionary> activePath)
    {
        lock (_gate)
        {
            _isReadOnly = value;
        }

        if (value)
        {
            SealValues();
        }

        for (var index = 0; TryGetMergedDictionary(index, out var dictionary); index++)
        {
            dictionary.SetReadOnly(value, activePath);
        }
    }

    /// <summary>Reads a current merged occurrence atomically without holding storage locks during sealing callbacks.</summary>
    /// <param name="index">The merged occurrence to read.</param>
    /// <param name="dictionary">The dictionary at the current occurrence, when present.</param>
    /// <returns>Whether the collection still contains the occurrence.</returns>
    private bool TryGetMergedDictionary(int index, [NotNullWhen(true)] out ResourceDictionary? dictionary)
    {
        lock (_gate)
        {
            ResourceDictionary[] merged = _mergedDictionaries.GetSnapshot();
            if (index >= merged.Length)
            {
                dictionary = null;
                return false;
            }

            dictionary = merged[index];
            return true;
        }
    }

    /// <summary>Seals a snapshot of local values without holding the dictionary storage lock during callbacks.</summary>
    private void SealValues()
    {
        object[] values;
        using (var storage = LockStorage())
        {
            values = new object[storage.Values.Count];
            storage.Values.Values.CopyTo(values, 0);
        }

        foreach (var value in values)
        {
            PrepareResourceValue(value);
        }
    }

    /// <summary>Offers the definition context and seals read-only values before checking entry mutation guards.</summary>
    /// <param name="value">The proposed resource value.</param>
    private void PrepareResourceValue(object value)
    {
        if (value is DependencyObject dependencyObject &&
            _inheritanceOwner?.TryGetTarget(out var owner) == true)
        {
            ResourceDictionaryInheritanceContextHelpers.ReconcileContext(this, owner, dependencyObject);
        }

        if (!IsReadOnly)
        {
            return;
        }

        SealValue(value);
    }

    /// <summary>Throws when a local entry mutation is attempted after read-only state is set.</summary>
    private void ThrowIfReadOnly()
    {
        if (!IsReadOnly)
        {
            return;
        }

        throw new InvalidOperationException("ResourceDictionary is read-only and cannot be modified.");
    }
}
