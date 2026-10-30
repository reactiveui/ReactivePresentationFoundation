// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-backed boundaries of first-evaluation cycle detection.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A root first evaluation has no incoming result edge and may reference its own instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredMarkupRootSelfReferenceDoesNotCreateResultCycle()
    {
        const string rootName = "deferredMarkupSelfRoot";
        var state = new DeferredMarkupState();
        using var writer = new XamlObjectWriter(new());
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(DeferredMarkupExtension));
            writer.WriteStartObject(type);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(rootName);
            writer.WriteEndMember();
            var extension = (DeferredMarkupExtension)writer.RootNameScope.FindName(rootName)!;
            writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.State)));
            writer.WriteValue(state);
            writer.WriteEndMember();
            writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.Input)));
            WriteCollectionReference(writer, rootName);
            writer.WriteEndMember();
            await Assert.That(state.Events.Count).IsEqualTo(0);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsSameReferenceAs(extension);
            await Assert.That(state.Input).IsSameReferenceAs(extension);
            await Assert.That(string.Join(",", state.Events)).IsEqualTo("ExtensionEnd,ProvideValue");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A deferred key depends on its dictionary, allowing the item to initialize first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredMarkupKeyCanReferenceItsInitializedDictionaryItem()
    {
        const string itemName = "deferredMarkupKeyItem";
        var state = new DeferredMarkupState();
        var dictionary = new Dictionary<object, object>();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = dictionary,
            AfterEndInitHandler = (_, args) =>
            {
                if (args.Instance is not DependencyNode)
                {
                    return;
                }

                state.Events.Add("ItemEnd");
            },
        });
        try
        {
            StartKeyDictionary(writer);
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(DependencyNode)));
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(itemName);
            writer.WriteEndMember();
            var item = (DependencyNode)writer.RootNameScope.FindName(itemName)!;
            writer.WriteStartMember(XamlLanguage.Key);
            WriteDeferredMarkupReference(writer, state, itemName, 0, 0);
            writer.WriteEndMember();
            await Assert.That(state.Events.Count).IsEqualTo(0);
            writer.WriteEndObject();
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(item.EndCalls).IsEqualTo(1);
            await Assert.That(state.Input).IsSameReferenceAs(item);
            await Assert.That(dictionary.Count).IsEqualTo(1);
            await Assert.That(dictionary[item]).IsSameReferenceAs(item);
            await Assert.That(string.Join(",", state.Events)).IsEqualTo("ItemEnd,ExtensionEnd,ProvideValue");
        }
        finally
        {
            writer.Clear();
        }
    }
}
