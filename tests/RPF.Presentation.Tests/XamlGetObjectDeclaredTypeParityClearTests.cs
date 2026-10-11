// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the live untyped scope retained when a getter clears its writer.</summary>
public sealed class XamlGetObjectDeclaredTypeParityClearTests
{
    /// <summary>The initial root and the root begun after clearing.</summary>
    private const int BothRootStarts = 2;

    /// <summary>A getter's result goes into Clear's scope and survives the following StartObject.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearDuringGetterRetainsReturnedInstanceForNextRoot()
    {
        var replacement = new XamlGetObjectDeclaredTypeParityReentrantHolder();
        var begun = new List<object>();
        var completed = new List<object>();
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) => begun.Add(args.Instance),
            AfterEndInitHandler = (_, args) => completed.Add(args.Instance),
        });
        var type = schema.GetXamlType(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder));
        writer.WriteStartObject(type);
        WriteMember(writer, type.GetMember(nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.ReturnedValue)), replacement);
        WriteMember(writer, type.GetMember(nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.OnGet)), (Action)writer.Clear);
        writer.WriteStartMember(RetrievalMember(schema));

        // WPF Clear pushes an untyped scope; WriteGetObject assigns to that live scope.
        writer.WriteGetObject();
        await Assert.That(writer.Result).IsNull();
        await Assert.That(begun.Count).IsEqualTo(1);
        writer.WriteStartObject(type);
        writer.WriteEndObject();

        await Assert.That(writer.Result).IsSameReferenceAs(replacement);
        await Assert.That(begun.Count).IsEqualTo(1);
        await Assert.That(completed.Count).IsEqualTo(1);
        await Assert.That(completed[0]).IsSameReferenceAs(replacement);
    }

    /// <summary>RootObjectInstance replaces a value returned into the cleared scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearDuringGetterRestoresConfiguredRootOnNextStartObject()
    {
        var replacement = new XamlGetObjectDeclaredTypeParityReentrantHolder();
        var holder = new XamlGetObjectDeclaredTypeParityReentrantHolder { ReturnedValue = replacement };
        var begun = new List<object>();
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings
        {
            RootObjectInstance = holder,
            AfterBeginInitHandler = (_, args) => begun.Add(args.Instance),
        });
        var type = schema.GetXamlType(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder));
        holder.OnGet = writer.Clear;
        writer.WriteStartObject(type);
        writer.WriteStartMember(RetrievalMember(schema));
        writer.WriteGetObject();
        writer.WriteStartObject(type);
        writer.WriteEndObject();

        await Assert.That(writer.Result).IsSameReferenceAs(holder);
        await Assert.That(begun.Count).IsEqualTo(BothRootStarts);
        await Assert.That(begun[1]).IsSameReferenceAs(holder);
    }

    /// <summary>A second Clear discards the getter result stored in the first cleared scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearAgainDiscardsRetrievedSentinelInstance()
    {
        var replacement = new XamlGetObjectDeclaredTypeParityReentrantHolder();
        var begun = new List<object>();
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) => begun.Add(args.Instance),
        });
        var type = schema.GetXamlType(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder));
        writer.WriteStartObject(type);
        WriteMember(writer, type.GetMember(nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.ReturnedValue)), replacement);
        WriteMember(writer, type.GetMember(nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.OnGet)), (Action)writer.Clear);
        writer.WriteStartMember(RetrievalMember(schema));
        writer.WriteGetObject();
        writer.Clear();
        writer.WriteStartObject(type);
        writer.WriteEndObject();

        await Assert.That(begun.Count).IsEqualTo(BothRootStarts);
        await Assert.That(writer.Result).IsSameReferenceAs(begun[1]);
        await Assert.That(ReferenceEquals(writer.Result, replacement)).IsFalse();
    }

    /// <summary>Builds explicit metadata for the read-only object property.</summary>
    /// <param name="schema">The writer schema.</param>
    /// <returns>The property supplied to GetObject.</returns>
    private static XamlMember RetrievalMember(XamlSchemaContext schema) =>
        new(typeof(XamlGetObjectDeclaredTypeParityReentrantHolder).GetProperty(nameof(XamlGetObjectDeclaredTypeParityReentrantHolder.Value))!, schema);

    /// <summary>Assigns an existing value before opening the retrieval member.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="member">The member receiving the value.</param>
    /// <param name="value">The value to assign.</param>
    private static void WriteMember(XamlObjectWriter writer, XamlMember member, object value)
    {
        writer.WriteStartMember(member);
        writer.WriteValue(value);
        writer.WriteEndMember();
    }
}
