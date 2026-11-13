// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Xml;

namespace System.Windows.Xps.Packaging;

/// <summary>Collects a fragment of page markup in memory until the page is put together.</summary>
internal sealed class XpsMarkupBuffer : IDisposable
{
    /// <summary>The text of the fragment.</summary>
    private readonly StringWriter _text = new(CultureInfo.InvariantCulture);

    /// <summary>The writer of the fragment, created on first use.</summary>
    private XmlTextWriter? _writer;

    /// <summary>Gets the writer of the fragment. Elements written without a namespace take the namespace of the page.</summary>
    internal XmlWriter Writer => _writer ??= new(_text);

    /// <inheritdoc/>
    public void Dispose()
    {
        _writer?.Dispose();
        _text.Dispose();
    }

    /// <summary>Gets the markup written so far.</summary>
    /// <returns>The markup.</returns>
    internal string GetMarkup()
    {
        _writer?.Flush();
        return _text.ToString();
    }
}
