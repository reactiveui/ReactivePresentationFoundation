// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Applies the OPC relationship transform to selectors sharing a source URI.</summary>
internal static class SignatureRelationshipTransform
{
    /// <summary>The namespace of the relationship document.</summary>
    private const string RelationshipNamespace = "http://schemas.openxmlformats.org/package/2006/relationships";

    /// <summary>The OPC attribute containing the relationship type selected by a type selector.</summary>
    private const string RelationshipTypeAttribute = nameof(PackageRelationshipSelectorType.Type);

    /// <summary>Selects, orders and canonicalizes the relationships selected from one source.</summary>
    /// <param name="package">The containing package.</param>
    /// <param name="selectors">The selectors sharing a source URI.</param>
    /// <param name="includeComments">Whether to use canonicalization with comments.</param>
    /// <returns>The canonical relationship document.</returns>
    internal static byte[] Transform(Package package, IEnumerable<PackageRelationshipSelector> selectors, bool includeComments)
    {
        using var input = Serialize(package, selectors);
        var transform = new XmlDsigC14NTransform(includeComments);
        transform.LoadInput(input);
        using var output = (Stream)transform.GetOutput(typeof(Stream));
        using var result = new MemoryStream();
        output.CopyTo(result);
        return result.ToArray();
    }

    /// <summary>Serializes the OPC relationship transform before optional canonicalization.</summary>
    /// <param name="package">The containing package.</param>
    /// <param name="selectors">The selectors sharing a source URI.</param>
    /// <returns>The relationship document positioned at its beginning; the caller owns the stream.</returns>
    internal static MemoryStream Serialize(Package package, IEnumerable<PackageRelationshipSelector> selectors)
    {
        var relationships = new SortedDictionary<string, PackageRelationship>(StringComparer.Ordinal);
        foreach (var selector in selectors)
        {
            foreach (var relationship in selector.Select(package))
            {
                if (!relationships.ContainsKey(relationship.Id))
                {
                    relationships.Add(relationship.Id, relationship);
                }
            }
        }

        var stream = new MemoryStream();
        try
        {
            var settings = new XmlWriterSettings
            {
                Encoding = Encoding.UTF8,
                OmitXmlDeclaration = true,
                CloseOutput = false,
            };
            using (var writer = XmlWriter.Create(stream, settings))
            {
                writer.WriteStartElement("Relationships", RelationshipNamespace);
                foreach (var relationship in relationships.Values)
                {
                    writer.WriteStartElement("Relationship");
                    writer.WriteAttributeString(RelationshipTypeAttribute, relationship.RelationshipType);
                    writer.WriteAttributeString("Target", relationship.TargetUri.OriginalString);
                    writer.WriteAttributeString(nameof(PackageRelationship.TargetMode), relationship.TargetMode.ToString());
                    writer.WriteAttributeString(nameof(PackageRelationship.Id), relationship.Id);
                    writer.WriteEndElement();
                }

                writer.WriteEndElement();
            }

            stream.Position = 0;
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
