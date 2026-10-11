// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks pending dictionary keys against pinned WPF fixup source.</summary>
/// <remarks>
/// ProcessNameFixup_UpdatePendingAddKey writes either Target.KeyHolder.Key or the pending
/// collection slot after the item leaves the stack. Logic_PendAssignmentToParentCollection
/// gives key and value tokens the same temporary index when both require resolution.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The name resolved as a pending dictionary key.</summary>
    private const string PendingKeyName = "pendingDictionaryKey";

    /// <summary>Dictionary key tokens resolve both before and after their item leaves the stack.</summary>
    /// <param name="beforeAttach">Whether a nested named value resolves the key before its item closes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DictionaryKeyReferenceRetainsIdentityAndInsertionOrder(bool beforeAttach)
    {
        var dictionary = new Dictionary<object, object>();
        var names = new NameScope();
        using var writer = CreateKeyDictionaryWriter(dictionary, names);
        try
        {
            StartKeyDictionary(writer);
            var itemType = writer.SchemaContext.GetXamlType(typeof(FixupRoot));
            writer.WriteStartObject(itemType);
            WritePendingDictionaryKey(writer);
            if (beforeAttach)
            {
                writer.WriteStartMember(itemType.GetMember(nameof(FixupRoot.Value)));
                WriteNamedKeyObject(writer);
                writer.WriteEndMember();
            }

            writer.WriteEndObject();
            var key = beforeAttach ? writer.RootNameScope.FindName(PendingKeyName)! : new object();
            if (!beforeAttach)
            {
                names.RegisterName(PendingKeyName, key);
                await Assert.That(dictionary.Count).IsEqualTo(0);
            }

            WriteConcreteKeySibling(writer);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(dictionary.Count).IsEqualTo(DictionaryEntryCount);
            var keys = new List<object>(dictionary.Keys);
            await Assert.That(keys[0]).IsSameReferenceAs(key);
            await Assert.That(keys[^1]).IsEqualTo(ConcreteDictionaryKey);
            await Assert.That(dictionary[key]).IsTypeOf<FixupRoot>();
            if (beforeAttach)
            {
                await Assert.That(((FixupRoot)dictionary[key]).Value).IsSameReferenceAs(key);
            }
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>One dictionary entry can retain separate unresolved key and value tokens.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryKeyAndValueReferencesResolveIntoSamePendingEntry()
    {
        var dictionary = new Dictionary<object, object>();
        var names = new NameScope();
        using var writer = CreateKeyDictionaryWriter(dictionary, names);
        try
        {
            StartKeyDictionary(writer);
            var referenceType = writer.SchemaContext.GetXamlType(typeof(Reference));
            writer.WriteStartObject(referenceType);
            WritePendingDictionaryKey(writer);
            writer.WriteStartMember(referenceType.GetMember(nameof(Reference.Name)));
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            writer.WriteEndObject();
            WriteConcreteKeySibling(writer);
            writer.WriteEndMember();
            await Assert.That(dictionary.Count).IsEqualTo(0);
            var key = new object();
            var value = new object();
            names.RegisterName(RequestedName, value);
            names.RegisterName(PendingKeyName, key);
            writer.WriteEndObject();
            await Assert.That(dictionary.Count).IsEqualTo(DictionaryEntryCount);
            var keys = new List<object>(dictionary.Keys);
            await Assert.That(keys[0]).IsSameReferenceAs(key);
            await Assert.That(keys[^1]).IsEqualTo(ConcreteDictionaryKey);
            await Assert.That(dictionary[key]).IsSameReferenceAs(value);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a supplied dictionary root with a live external name dictionary.</summary>
    /// <param name="dictionary">The observable dictionary.</param>
    /// <param name="names">The external name dictionary.</param>
    /// <returns>The configured writer.</returns>
    private static XamlObjectWriter CreateKeyDictionaryWriter(Dictionary<object, object> dictionary, NameScope names) =>
        new(new(), new XamlObjectWriterSettings { RootObjectInstance = dictionary, ExternalNameScope = names });

    /// <summary>Opens the root dictionary's items.</summary>
    /// <param name="writer">The writer under test.</param>
    private static void StartKeyDictionary(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(Dictionary<object, object>)));
        writer.WriteStartMember(XamlLanguage.Items);
    }

    /// <summary>Writes a direct reference as the current item's dictionary key.</summary>
    /// <param name="writer">The writer under test.</param>
    private static void WritePendingDictionaryKey(XamlObjectWriter writer)
    {
        writer.WriteStartMember(XamlLanguage.Key);
        WriteCollectionReference(writer, PendingKeyName);
        writer.WriteEndMember();
    }

    /// <summary>Writes the nested named object that resolves the pending key.</summary>
    /// <param name="writer">The writer under test.</param>
    private static void WriteNamedKeyObject(XamlObjectWriter writer)
    {
        writer.WriteStartObject(XamlLanguage.Object);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(PendingKeyName);
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Writes an ordinary sibling after a pending dictionary item.</summary>
    /// <param name="writer">The writer under test.</param>
    private static void WriteConcreteKeySibling(XamlObjectWriter writer)
    {
        writer.WriteStartObject(XamlLanguage.Object);
        WriteDictionaryKey(writer, ConcreteDictionaryKey);
        writer.WriteEndObject();
    }
}
