// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml.Tests;

/// <summary>
/// Checks that a static resource that a changed value of a deferred dictionary holds is written as WPF's BAML writer writes it: in the header
/// of the key of the value, with a reference in the value, as <c>BamlRecordWriter.WriteDeferableContent</c> and
/// <c>BamlRecordWriter.WritePropertyWithExtension</c> of dotnet/wpf v11.0.0 do.
/// </summary>
public sealed partial class BamlLocalizerPropertyRecordTests
{
    /// <summary>The text of a static resource whose key is not in the string table of the dictionaries.</summary>
    private const string StaticFoo = "{StaticResource Foo}";

    /// <summary>The first string of the string table that follows the key.</summary>
    private const string FirstString = "first";

    /// <summary>The second string of the string table, which has the identifier <see cref="SecondStringId"/>.</summary>
    private const string SecondString = "second";

    /// <summary>The third string of the string table, which has the identifier <see cref="OtherStringId"/>.</summary>
    private const string OtherString = "other";

    /// <summary>The identifier of the second string.</summary>
    private const long SecondStringId = 2;

    /// <summary>The identifier of the third string.</summary>
    private const long OtherStringId = 3;

    /// <summary>The number of the third resource of a key.</summary>
    private const long ThirdResource = 2;

    /// <summary>The number of values that the dictionaries of the tests have.</summary>
    private const int ValueCount = 2;

    /// <summary>The full name of the type of the dictionary.</summary>
    private const string DictionaryClass = "System.Windows.ResourceDictionary";

    /// <summary>The line of the key of a value.</summary>
    private const string KeyLine = "Key ButtonBrush";

    /// <summary>The line of the Uid of a button.</summary>
    private const string UidLine = "DefAttribute";

    /// <summary>The line of the reference to a resource from the content of a button.</summary>
    private const string ContentReference = "PropertyWithStaticResourceId System.Windows.Controls.ContentControl.Content #";

    /// <summary>The line of the record of a resource whose key is the string ButtonBrush.</summary>
    private const string ButtonBrushResource = "OptimizedStaticResource 0 ButtonBrush";

    /// <summary>The names of the strings of the string table of the dictionaries of the tests, in the order of their identifiers.</summary>
    private static readonly List<string> StringIds = [ResourceKey, FirstString, SecondString, OtherString];

    /// <summary>The records of the second button of the dictionaries of the tests.</summary>
    private static readonly string[] SecondButton =
    [
        ElementLine(ButtonClass),
        UidLine,
        "Property System.Windows.Controls.ContentControl.Content = Second",
        ElementEnd,
    ];

    /// <summary>A static resource of a changed value is written in the header of the key of the value and the value refers to it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticResourceOfADeferredValueIsWrittenWithTheKey()
    {
        var bytes = DeferredDocument([[], []], AddPlainContent);

        var updated = UpdateProperty(bytes, new(ButtonUid, ContentOwner, ContentProperty), StaticFoo);

        await Assert.That(DescribeDictionary(updated)).IsEquivalentTo(
            [
                "StringInfo Foo",
                KeyLine,
                "OptimizedStaticResource 0 Foo",
                KeyLine,
                ElementLine(ButtonClass),
                UidLine,
                ContentReference + 0,
                ElementEnd,
                .. SecondButton,
            ]);
    }

    /// <summary>A key of a resource that is already in the string table is not defined again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticResourceKeyThatTheStringTableHasIsNotDefinedAgain()
    {
        var bytes = DeferredDocument([[], []], AddPlainContent);

        var updated = UpdateProperty(bytes, new(ButtonUid, ContentOwner, ContentProperty), "{StaticResource ButtonBrush}");

        await Assert.That(DescribeDictionary(updated)).IsEquivalentTo(
            [
                KeyLine,
                ButtonBrushResource,
                KeyLine,
                ElementLine(ButtonClass),
                UidLine,
                ContentReference + 0,
                ElementEnd,
                .. SecondButton,
            ]);
    }

    /// <summary>The offsets of the keys point at their values after the records of the resources were added.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyOffsetsFollowTheValues()
    {
        var bytes = DeferredDocument([[], []], AddPlainContent);

        var updated = UpdateProperty(bytes, new(ButtonUid, ContentOwner, ContentProperty), StaticFoo);

        var records = BamlRecordParser.Parse(updated).Records;
        List<BamlRecord> keys = [];
        List<BamlRecord> buttons = [];
        foreach (var record in records)
        {
            if (record.Type == BamlRecordType.DefAttributeKeyString)
            {
                keys.Add(record);
            }
            else if (record.Type == BamlRecordType.ElementStart && record.Numbers[0] == BamlTestDocument.KnownType(ButtonClass))
            {
                buttons.Add(record);
            }
        }

        await Assert.That(keys.Count).IsEqualTo(ValueCount);
        await Assert.That(keys[0].Anchor).IsSameReferenceAs(buttons[0]);
        await Assert.That(keys[1].Anchor).IsSameReferenceAs(buttons[1]);
        await Assert.That(keys[0].Numbers[1]).IsEqualTo(0L);

        // The map table records of a stream move to the front when it is read, so the second update is the one that is stable.
        var again = Update(updated, Extract(updated, false));
        await Assert.That(Update(again, Extract(again, false))).IsEquivalentTo(again);
    }

    /// <summary>The resources of a value are numbered in the order in which the value uses them, and the ones it does not use are dropped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResourcesAreNumberedInTheOrderOfUse()
    {
        var bytes = DeferredDocument(
            [[FirstString, SecondString, ResourceKey], []],
            static document =>
            {
                _ = document.Add(BamlRecordType.Property, [BamlTestDocument.KnownProperty("FrameworkElement_Name")], "x");
                _ = document.Add(BamlRecordType.PropertyWithStaticResourceId, [Content(), ThirdResource]);
            });

        var updated = UpdateProperty(bytes, new(ButtonUid, FrameworkElementOwner, "Name"), StaticFoo);

        await Assert.That(DescribeDictionary(updated)).IsEquivalentTo(
            [
                "StringInfo Foo",
                KeyLine,
                "OptimizedStaticResource 0 Foo",
                ButtonBrushResource,
                KeyLine,
                ElementLine(ButtonClass),
                UidLine,
                "PropertyWithStaticResourceId System.Windows.FrameworkElement.Name #0",
                ContentReference + 1,
                ElementEnd,
                .. SecondButton,
            ]);
    }

    /// <summary>A reference that is replaced by a value that is not a static resource drops its resource from the list of the key.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedReferenceDropsItsResource()
    {
        var bytes = DeferredDocument([[ResourceKey], []], static document => document.Add(BamlRecordType.PropertyWithStaticResourceId, [Content(), 0]));

        var updated = UpdateProperty(bytes, new(ButtonUid, ContentOwner, ContentProperty), "Plain");

        await Assert.That(DescribeDictionary(updated)).IsEquivalentTo(
            [
                KeyLine,
                KeyLine,
                ElementLine(ButtonClass),
                UidLine,
                "PropertyWithConverter System.Windows.Controls.ContentControl.Content = Plain [StringConverter]",
                ElementEnd,
                .. SecondButton,
            ]);
    }

    /// <summary>A dynamic resource of a deferred value stays a property with an extension, which WPF does not move into the key.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DynamicResourceOfADeferredValueIsNotMoved()
    {
        var bytes = DeferredDocument([[], []], AddPlainContent);

        var updated = UpdateProperty(bytes, new(ButtonUid, ContentOwner, ContentProperty), "{DynamicResource ButtonBrush}");

        await Assert.That(DescribeDictionary(updated)).IsEquivalentTo(
            [
                KeyLine,
                KeyLine,
                ElementLine(ButtonClass),
                UidLine,
                $"{ContentExtension}.DynamicResourceExtension string ButtonBrush",
                ElementEnd,
                .. SecondButton,
            ]);
    }

    /// <summary>A value that has no key of its own keeps the property with an extension, because there is no list to put the resource in.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueWithoutAKeyKeepsThePropertyWithAnExtension()
    {
        var bytes = DeferredDocument([[]], AddPlainContent);

        var updated = UpdateProperty(bytes, new(ButtonUid, ContentOwner, ContentProperty), "{StaticResource ButtonBrush}");

        await Assert.That(DescribeDictionary(updated)).IsEquivalentTo(
            [
                KeyLine,
                ElementLine(ButtonClass),
                UidLine,
                $"{ContentExtension}.StaticResourceExtension string ButtonBrush",
                ElementEnd,
                .. SecondButton,
            ]);
    }

    /// <summary>A document that is not changed is written as it was.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnchangedDeferredDictionaryIsWrittenAsItWas()
    {
        var bytes = DeferredDocument([[ResourceKey, FirstString], [OtherString]], static document => document.Add(BamlRecordType.PropertyWithStaticResourceId, [Content(), 1]));

        await Assert.That(Update(bytes, Extract(bytes, false))).IsEquivalentTo(bytes);
    }

    /// <summary>Creates a dictionary of two buttons, which has a key for each list of resources that is given.</summary>
    /// <param name="keyResources">The resources of each key, as the names of the strings that are their keys.</param>
    /// <param name="addFirstProperties">Adds the records of the properties of the first button after its Uid.</param>
    /// <returns>The bytes of the document.</returns>
    private static byte[] DeferredDocument(string[][] keyResources, Action<BamlTestDocument> addFirstProperties)
    {
        var document = Header();
        _ = document.Add(BamlRecordType.StringInfo, [1], FirstString);
        _ = document.Add(BamlRecordType.StringInfo, [SecondStringId], SecondString);
        _ = document.Add(BamlRecordType.StringInfo, [OtherStringId], OtherString);
        _ = document.Element(DictionaryClass);
        var content = document.Add(BamlRecordType.DeferableContentStart, [0]);
        List<BamlRecord> keys = [];
        foreach (var resources in keyResources)
        {
            keys.Add(document.Add(BamlRecordType.DefAttributeKeyString, [0, 0, 1, 1]));
            foreach (var resource in resources)
            {
                _ = document.Add(BamlRecordType.OptimizedStaticResource, [0, StringIds.IndexOf(resource)]);
            }
        }

        var firstValue = document.Add(BamlRecordType.ElementStart, [BamlTestDocument.KnownType(ButtonClass), 0]);
        _ = document.Add(BamlRecordType.DefAttribute, [BamlMapTable.UidStringId], ButtonUid);
        addFirstProperties(document);
        _ = document.EndElement();
        var secondValue = document.Add(BamlRecordType.ElementStart, [BamlTestDocument.KnownType(ButtonClass), 0]);
        _ = document.Add(BamlRecordType.DefAttribute, [BamlMapTable.UidStringId], "Button_2");
        _ = document.Add(BamlRecordType.Property, [Content()], "Second");
        _ = document.EndElement();
        var end = document.Add(BamlRecordType.ElementEnd, []);
        _ = document.End();
        content.AnchorBase = content;
        content.Anchor = end;
        for (var index = 0; index < keys.Count; index++)
        {
            keys[index].AnchorBase = firstValue;
            keys[index].Anchor = index == 0 ? firstValue : secondValue;
        }

        return document.ToBytes();
    }

    /// <summary>Adds the content of the first button as a plain text.</summary>
    /// <param name="document">The document.</param>
    private static void AddPlainContent(BamlTestDocument document) => _ = document.Add(BamlRecordType.Property, [Content()], OriginalContent);

    /// <summary>Describes the records of the dictionary of a document after the start of its content.</summary>
    /// <param name="bytes">The BAML.</param>
    /// <returns>A line for every record between the start of the content and the end of the dictionary.</returns>
    private static string[] DescribeDictionary(byte[] bytes)
    {
        var records = BamlRecordParser.Parse(bytes).Records;
        var map = Map(bytes);
        var start = records.FindIndex(static record => record.Type == BamlRecordType.DeferableContentStart);
        List<string> lines = [];

        // The last two records end the dictionary and the document.
        for (var index = start + 1; index < records.Count - EndingRecordCount; index++)
        {
            lines.Add(DescribeDeferred(records[index], map));
        }

        return [.. lines];
    }

    /// <summary>Describes a record of deferred content.</summary>
    /// <param name="record">The record.</param>
    /// <param name="map">The map table of the document.</param>
    /// <returns>The description.</returns>
    private static string DescribeDeferred(BamlRecord record, BamlMapTable map) => record.Type switch
    {
        BamlRecordType.StringInfo => $"StringInfo {record.Value}",
        BamlRecordType.DefAttributeKeyString => $"Key {map.GetString((short)record.Numbers[0])}",
        BamlRecordType.OptimizedStaticResource => $"OptimizedStaticResource {record.Numbers[0]} {map.GetString((short)record.Numbers[1])}",
        BamlRecordType.PropertyWithStaticResourceId => $"PropertyWithStaticResourceId {Attribute(map, record)} #{record.Numbers[1]}",
        BamlRecordType.DefAttribute => UidLine,
        _ => Describe(record, map),
    };
}
