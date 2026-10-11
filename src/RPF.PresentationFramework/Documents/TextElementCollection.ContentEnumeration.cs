// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Exposes physical content while an editing operation extracts inline shell tags.</summary>
public partial class TextElementCollection<TextElementType>
    where TextElementType : TextElement
{
    /// <summary>Detects a transient bare-text entry without changing ordinary collection navigation.</summary>
    /// <returns>Whether public navigation must expose extracted content.</returns>
    private bool HasExtractedEditingShell()
    {
        if (_owner is not TextBlock)
        {
            return false;
        }

        foreach (var item in _items)
        {
            if (item is Run { IsHostedEditingShellExtracted: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Enumerates physical element scopes through the typed collection contract.</summary>
    /// <returns>The element navigator.</returns>
    private IEnumerator<TextElementType> EnumeratePhysicalElements()
    {
        foreach (var item in _items)
        {
            // Untagged characters are scoped by the host. Like the native
            // element navigator, the typed contract casts that actual scope.
            yield return item is Run { IsHostedEditingShellExtracted: true }
                ? (TextElementType)(object)_owner
                : item;
        }
    }

    /// <summary>Enumerates untagged text and existing elements through the content contract.</summary>
    /// <returns>The physical content navigator.</returns>
    private IEnumerator EnumeratePhysicalContent()
    {
        foreach (var item in _items)
        {
            yield return item is Run { IsHostedEditingShellExtracted: true } extracted
                ? extracted.PhysicalText
                : item;
        }
    }
}
