// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks declared-type ambient lookup and collection dispatch on retrieved frames.</summary>
public sealed class XamlGetObjectCompletionParityDeclaredTypeTests
{
    /// <summary>Both scalar and object item nodes use the declared collection's Add method.</summary>
    /// <param name="scalarValue">Whether to supply an existing item with WriteValue.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetrievedCollectionDispatchUsesDeclaredType(bool scalarValue)
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder);
        StartRetrievedMember(writer, nameof(XamlGetObjectCompletionParityHolder.DeclaredItems));
        writer.WriteStartMember(XamlLanguage.Items);
        if (scalarValue)
        {
            writer.WriteValue(new XamlGetObjectCompletionParityLeaf());
        }
        else
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityLeaf)));
            writer.WriteEndObject();
        }

        // Native Runtime.Add dispatches via collectionType.Invoker; GetObject stores the member type.
        writer.WriteEndMember();
        EndRetrievedMember(writer);
        var runtimeCollection = (XamlGetObjectCompletionParityDerivedCollection)holder.DeclaredItems;
        await Assert.That(holder.DeclaredItems.Count).IsEqualTo(1);
        await Assert.That(runtimeCollection.RuntimeAddCalls).IsEqualTo(0);
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>Ambient object queries match the declared frame type while returning its actual instance.</summary>
    /// <param name="queryDerived">Whether to request the runtime-only ambient type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetrievedAmbientObjectMatchesDeclaredType(bool queryDerived)
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder);
        StartRetrievedMember(writer, nameof(XamlGetObjectCompletionParityHolder.Ambient));
        WriteAmbientProbe(writer, queryDerived, false);
        EndRetrievedMember(writer);

        // WPF ObjectWriterContext.FindAmbientValues tests frame.XamlType.CanAssignTo(requestedType).
        if (queryDerived)
        {
            await Assert.That(holder.Ambient.Probe).IsNull();
        }
        else
        {
            await Assert.That(holder.Ambient.Probe).IsSameReferenceAs(holder.Ambient);
        }

        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>Ambient member queries cannot discover members declared only on the runtime type.</summary>
    /// <param name="queryDerived">Whether to request a runtime-only ambient property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetrievedAmbientPropertyMatchesDeclaredOwner(bool queryDerived)
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder);
        StartRetrievedMember(writer, nameof(XamlGetObjectCompletionParityHolder.Ambient));
        WriteAmbientProbe(writer, queryDerived, true);
        EndRetrievedMember(writer);

        // Native ambient member traversal tests the frame type against the member's DeclaringType.
        await Assert.That(holder.Ambient.Probe).IsEqualTo(queryDerived ? null : "base");
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>Creates a writer for the supplied holder.</summary>
    /// <param name="holder">The supplied root.</param>
    /// <returns>The object writer.</returns>
    private static XamlObjectWriter CreateWriter(XamlGetObjectCompletionParityHolder holder) =>
        new(new XamlSchemaContext(), new XamlObjectWriterSettings { RootObjectInstance = holder });

    /// <summary>Starts the holder root and retrieves its specified member.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="name">The member to retrieve.</param>
    private static void StartRetrievedMember(XamlObjectWriter writer, string name)
    {
        var holderType = writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityHolder));
        writer.WriteStartObject(holderType);
        var member = new XamlMember(typeof(XamlGetObjectCompletionParityHolder).GetProperty(name)!, writer.SchemaContext);
        writer.WriteStartMember(member);
        writer.WriteGetObject();
    }

    /// <summary>Ends the retrieved frame, its owning member and the supplied root.</summary>
    /// <param name="writer">The active writer.</param>
    private static void EndRetrievedMember(XamlObjectWriter writer)
    {
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Writes a configured ambient probe into the retrieved object's ordinary member.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="queryDerived">Whether the query requests runtime-only metadata.</param>
    /// <param name="queryProperty">Whether to query an ambient member rather than an object.</param>
    private static void WriteAmbientProbe(XamlObjectWriter writer, bool queryDerived, bool queryProperty)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityAmbientBase));
        var extensionType = writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityAmbientExtension));
        writer.WriteStartMember(type.GetMember(nameof(XamlGetObjectCompletionParityAmbientBase.Probe)));
        writer.WriteStartObject(extensionType);
        WriteBoolean(writer, extensionType.GetMember(nameof(XamlGetObjectCompletionParityAmbientExtension.QueryDerived)), queryDerived);
        WriteBoolean(writer, extensionType.GetMember(nameof(XamlGetObjectCompletionParityAmbientExtension.QueryProperty)), queryProperty);
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Writes a boolean configuration member on the current extension.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="member">The extension's configuration member.</param>
    /// <param name="value">The setting value.</param>
    private static void WriteBoolean(XamlObjectWriter writer, XamlMember member, bool value)
    {
        writer.WriteStartMember(member);
        writer.WriteValue(value);
        writer.WriteEndMember();
    }
}
