// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks dictionary value tokens through the source-derived pending-add path.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The key whose value is supplied by a forward reference.</summary>
    private const string PendingDictionaryKey = "pending";

    /// <summary>The key of the concrete dictionary entry following the pending reference.</summary>
    private const string ConcreteDictionaryKey = "concrete";

    /// <summary>The resolved reference and the concrete dictionary entry.</summary>
    private const int DictionaryEntryCount = 2;

    /// <summary>Dictionary values resolve to their referents before queued entries are added.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryReferenceValueDefersConcreteSiblingUntilResolution()
    {
        var dictionary = new Dictionary<string, object>();
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = dictionary,
            ExternalNameScope = names,
        });
        try
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(Dictionary<string, object>)));
            writer.WriteStartMember(XamlLanguage.Items);
            var referenceType = writer.SchemaContext.GetXamlType(typeof(Reference));
            writer.WriteStartObject(referenceType);
            WriteDictionaryKey(writer, PendingDictionaryKey);
            writer.WriteStartMember(referenceType.GetMember(nameof(Reference.Name)));
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteStartObject(XamlLanguage.Object);
            WriteDictionaryKey(writer, ConcreteDictionaryKey);
            writer.WriteEndObject();
            writer.WriteEndMember();
            await Assert.That(dictionary.Count).IsEqualTo(0);
            var expected = new object();
            names.RegisterName(RequestedName, expected);
            writer.WriteEndObject();
            await Assert.That(dictionary.Count).IsEqualTo(DictionaryEntryCount);
            await Assert.That(dictionary[PendingDictionaryKey]).IsSameReferenceAs(expected);
            await Assert.That(dictionary[ConcreteDictionaryKey]).IsNotNull();
            await Assert.That(dictionary[ConcreteDictionaryKey]).IsNotSameReferenceAs(expected);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes an explicit key for the active dictionary item.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="key">The dictionary key.</param>
    private static void WriteDictionaryKey(XamlObjectWriter writer, string key)
    {
        writer.WriteStartMember(XamlLanguage.Key);
        writer.WriteValue(key);
        writer.WriteEndMember();
    }
}
