// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, FixedSchema.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Text;
using System.Xml;

namespace System.Windows.Documents;

/// <summary>Enforces WPF's XPS source XML encoding and parser settings.</summary>
/// <remarks>
/// This unwired reader owns its source stream. It supplies no compatibility preprocessing,
/// schema validation, root or URI validation, package checks, or object loading.
/// It uses managed XML APIs across platforms; Native AOT support requires separate verification.
/// </remarks>
internal sealed class XpsXmlSourceReader : XmlTextReader
{
    /// <summary>Whether the first successful read established an accepted encoding.</summary>
    private bool _encodingChecked;

    /// <summary>Initializes a new instance of the <see cref="XpsXmlSourceReader"/> class.</summary>
    /// <param name="stream">The owned source stream.</param>
    private XpsXmlSourceReader(Stream stream)
        : base(stream)
    {
        DtdProcessing = DtdProcessing.Prohibit;
        Normalization = true;
        XmlResolver = null;
    }

    /// <inheritdoc/>
    public override bool Read()
    {
        bool result = base.Read();
        if (!result || _encodingChecked)
        {
            return result;
        }

        if (NodeType == XmlNodeType.XmlDeclaration)
        {
            string? declaredEncoding = base["encoding"];
            if (declaredEncoding?.Equals(Encoding.Unicode.WebName, StringComparison.OrdinalIgnoreCase) == false &&
                declaredEncoding?.Equals(Encoding.UTF8.WebName, StringComparison.OrdinalIgnoreCase) == false)
            {
                throw new FileFormatException(XpsValidationMessages.UnsupportedEncoding);
            }
        }

        if (Encoding is not UTF8Encoding and not UnicodeEncoding)
        {
            throw new FileFormatException(XpsValidationMessages.UnsupportedEncoding);
        }

        _encodingChecked = true;
        return result;
    }

    /// <summary>Creates an encoding-enforcing reader owning the supplied stream.</summary>
    /// <param name="stream">The owned XML byte stream.</param>
    /// <returns>The source XML reader.</returns>
    internal static XmlReader CreateSource(Stream stream) => new XpsXmlSourceReader(stream);
}
