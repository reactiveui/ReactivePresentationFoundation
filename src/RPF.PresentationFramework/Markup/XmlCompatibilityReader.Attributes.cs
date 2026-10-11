// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.

namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <inheritdoc/>
    public override string GetAttribute(int i)
    {
        string result;
        if (_ignoredAttributeCount == 0)
        {
            result = Reader.GetAttribute(i);
        }
        else
        {
            SaveReaderPosition();
            MoveToAttribute(i);
            result = Reader.Value;
            RestoreReaderPosition();
        }

        return result;
    }

    /// <inheritdoc/>
    public override string? GetAttribute(string name)
    {
        string? result = null;
        if (_ignoredAttributeCount == 0)
        {
            result = Reader.GetAttribute(name);
        }
        else
        {
            SaveReaderPosition();
            if (MoveToAttribute(name))
            {
                result = Reader.Value;
                RestoreReaderPosition();
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public override string? GetAttribute(string name, string? namespaceURI)
    {
        string? result = null;
        if (_ignoredAttributeCount == 0 || !ShouldIgnoreNamespace(namespaceURI!))
        {
            result = Reader.GetAttribute(name, namespaceURI);
        }

        return result;
    }

    /// <inheritdoc/>
    public override void MoveToAttribute(int i)
    {
        if (_ignoredAttributeCount == 0)
        {
            Reader.MoveToAttribute(i);
        }
        else if (i < 0 || i >= AttributeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(i));
        }
        else
        {
            _ = Reader.MoveToFirstAttribute();
            while (true)
            {
                if (ShouldIgnoreNamespace(NamespaceURI))
                {
                    _ = Reader.MoveToNextAttribute();
                    continue;
                }

                var currentIndex = i;
                i--;
                if (currentIndex == 0)
                {
                    break;
                }

                _ = Reader.MoveToNextAttribute();
            }
        }
    }

    /// <inheritdoc/>
    public override bool MoveToAttribute(string name)
    {
        bool result;
        if (_ignoredAttributeCount == 0)
        {
            result = Reader.MoveToAttribute(name);
        }
        else
        {
            SaveReaderPosition();
            result = Reader.MoveToAttribute(name);
            if (result && ShouldIgnoreNamespace(NamespaceURI))
            {
                result = false;
                RestoreReaderPosition();
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public override bool MoveToAttribute(string name, string? ns)
    {
        bool result;
        if (_ignoredAttributeCount == 0)
        {
            result = Reader.MoveToAttribute(name, ns);
        }
        else
        {
            SaveReaderPosition();
            result = Reader.MoveToAttribute(name, ns);
            if (result && ShouldIgnoreNamespace(ns!))
            {
                result = false;
                RestoreReaderPosition();
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public override bool MoveToFirstAttribute()
    {
        bool result = HasAttributes;
        if (result)
        {
            MoveToAttribute(0);
        }

        return result;
    }

    /// <inheritdoc/>
    public override bool MoveToNextAttribute()
    {
        bool result;
        if (_ignoredAttributeCount == 0)
        {
            result = Reader.MoveToNextAttribute();
        }
        else
        {
            SaveReaderPosition();
            result = Reader.MoveToNextAttribute();
            if (result)
            {
                result = SkipToKnownAttribute();
                if (!result)
                {
                    RestoreReaderPosition();
                }
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public override string? LookupNamespace(string prefix)
    {
        string? namespaceName = Reader.LookupNamespace(prefix);
        if (namespaceName is not null)
        {
            namespaceName = GetMappedNamespace(namespaceName);
        }

        return namespaceName;
    }
}
