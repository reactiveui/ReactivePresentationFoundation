// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks retrieved-frame completion against the checked-in native writer source.</summary>
public sealed class XamlGetObjectCompletionParityTests
{
    /// <summary>The number of independent child objects supplied to the collection.</summary>
    private const int CollectionItemCount = 2;

    /// <summary>The line of the first attempted completion.</summary>
    private const int SourceLine = 19;

    /// <summary>The position of the first attempted completion.</summary>
    private const int SourcePosition = 7;

    /// <summary>The line of the repeated attempted completion.</summary>
    private const int RetryLine = 23;

    /// <summary>The position of the repeated attempted completion.</summary>
    private const int RetryPosition = 11;

    /// <summary>A namespace declaration before GetObject belongs to the retrieved frame.</summary>
    /// <param name="declareNestedScope">Whether the retrieved object shadows and adds mappings.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetrievedCompletionRestoresParentNamespaces(bool declareNestedScope)
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder);
        writer.WriteNamespace(new("urn:parent", "scope"));
        StartRoot(writer);
        writer.WriteStartMember(HolderMember(writer, nameof(XamlGetObjectCompletionParityHolder.Value)));
        if (declareNestedScope)
        {
            writer.WriteNamespace(new("urn:retrieved", "scope"));
            writer.WriteNamespace(new("urn:local", "local"));
        }

        // Native WriteNamespace pushes a scope reused by GetObject; EndObject pops it.
        writer.WriteGetObject();
        WriteScope(writer, writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityLeaf)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        WriteScope(writer, writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityHolder)));
        writer.WriteEndObject();

        var expected = declareNestedScope ? "urn:retrieved|urn:local" : "urn:parent|<missing>";
        await Assert.That(holder.Value.Scope).IsEqualTo(expected);
        await Assert.That(holder.Scope).IsEqualTo("urn:parent|<missing>");
        await Assert.That(holder.ValueAssignments).IsEqualTo(0);
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>Retrieval after an ordinary object assignment fails before its frame is popped.</summary>
    /// <param name="skipDuplicatePropertyCheck">Whether duplicate StartMember checks are skipped.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetrievedCompletionRejectsAssignedParentAndRetainsFrame(bool skipDuplicatePropertyCheck)
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder, skipDuplicatePropertyCheck);
        StartRoot(writer);
        var member = HolderMember(writer, nameof(XamlGetObjectCompletionParityHolder.Value));
        writer.WriteStartMember(member);
        WriteLeaf(writer);
        var assigned = holder.Value;
        writer.WriteGetObject();
        writer.SetLineInfo(SourceLine, SourcePosition);

        // Native retrieved EndObject checks ParentIsPropertyValueSet before publishing or popping.
        var failure = await Assert.That(() => writer.WriteEndObject()).Throws<XamlDuplicateMemberException>();
        await AssertDuplicate(failure!, writer, member, SourceLine, SourcePosition);
        await Assert.That(writer.Result).IsNull();
        writer.SetLineInfo(RetryLine, RetryPosition);
        var retry = await Assert.That(() => writer.WriteEndObject()).Throws<XamlDuplicateMemberException>();
        await AssertDuplicate(retry!, writer, member, RetryLine, RetryPosition);
        await Assert.That(holder.Value).IsSameReferenceAs(assigned);
        await Assert.That(holder.ValueAssignments).IsEqualTo(1);
        await Assert.That(writer.Result).IsNull();
        writer.Clear();
    }

    /// <summary>Multiple object children cannot replace the value within one ordinary member.</summary>
    /// <param name="skipDuplicatePropertyCheck">Whether duplicate StartMember checks are skipped.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedObjectValuesRejectSecondAssignment(bool skipDuplicatePropertyCheck)
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder, skipDuplicatePropertyCheck);
        StartRoot(writer);
        var member = HolderMember(writer, nameof(XamlGetObjectCompletionParityHolder.Value));
        writer.WriteStartMember(member);
        WriteLeaf(writer);
        var assigned = holder.Value;
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityLeaf)));
        writer.SetLineInfo(SourceLine, SourcePosition);
        var failure = await Assert.That(() => writer.WriteEndObject()).Throws<XamlDuplicateMemberException>();

        await AssertDuplicate(failure!, writer, member, SourceLine, SourcePosition);
        await Assert.That(holder.Value).IsSameReferenceAs(assigned);
        await Assert.That(holder.ValueAssignments).IsEqualTo(1);
        writer.Clear();
    }

    /// <summary>Completing a retrieved value alone does not mark its parent member assigned.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConsecutiveRetrievedObjectsDoNotAssignParentMember()
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder);
        StartRoot(writer);
        writer.WriteStartMember(HolderMember(writer, nameof(XamlGetObjectCompletionParityHolder.Value)));
        writer.WriteGetObject();
        writer.WriteEndObject();
        writer.WriteGetObject();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();

        await Assert.That(holder.ValueAssignments).IsEqualTo(0);
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>EndMember resets the per-member assignment flag before another retrieval.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EndMemberResetsAssignedParentBeforeAnotherRetrieval()
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder, true);
        StartRoot(writer);
        var member = HolderMember(writer, nameof(XamlGetObjectCompletionParityHolder.Value));
        writer.WriteStartMember(member);
        WriteLeaf(writer);
        var assigned = holder.Value;
        writer.WriteEndMember();
        writer.WriteStartMember(member);
        writer.WriteGetObject();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();

        await Assert.That(holder.Value).IsSameReferenceAs(assigned);
        await Assert.That(holder.ValueAssignments).IsEqualTo(1);
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>The Items directive accepts multiple child values in a retrieved collection.</summary>
    /// <param name="skipDuplicatePropertyCheck">Whether duplicate StartMember checks are skipped.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetrievedCollectionItemsAcceptMultipleObjects(bool skipDuplicatePropertyCheck)
    {
        var holder = new XamlGetObjectCompletionParityHolder();
        using var writer = CreateWriter(holder, skipDuplicatePropertyCheck);
        StartRoot(writer);
        writer.WriteStartMember(HolderMember(writer, nameof(XamlGetObjectCompletionParityHolder.Items)));
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        WriteLeaf(writer);
        WriteLeaf(writer);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();

        await Assert.That(holder.Items.Count).IsEqualTo(CollectionItemCount);
        await Assert.That(holder.Items[0]).IsTypeOf<XamlGetObjectCompletionParityLeaf>();
        await Assert.That(holder.Items[1]).IsTypeOf<XamlGetObjectCompletionParityLeaf>();
        await Assert.That(writer.Result).IsSameReferenceAs(holder);
    }

    /// <summary>Creates a writer with the supplied root and duplicate-member setting.</summary>
    /// <param name="holder">The supplied root.</param>
    /// <param name="skipDuplicatePropertyCheck">Whether duplicate StartMember checks are skipped.</param>
    /// <returns>The object writer.</returns>
    private static XamlObjectWriter CreateWriter(XamlGetObjectCompletionParityHolder holder, bool skipDuplicatePropertyCheck = false) =>
        new(new XamlSchemaContext(), new XamlObjectWriterSettings
        {
            RootObjectInstance = holder,
            SkipDuplicatePropertyCheck = skipDuplicatePropertyCheck,
        });

    /// <summary>Starts the supplied root object.</summary>
    /// <param name="writer">The active writer.</param>
    private static void StartRoot(XamlObjectWriter writer) =>
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityHolder)));

    /// <summary>Gets a member on the supplied root type.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="name">The ordinary member name.</param>
    /// <returns>The member metadata.</returns>
    private static XamlMember HolderMember(XamlObjectWriter writer, string name) =>
        writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityHolder)).GetMember(name);

    /// <summary>Writes a new leaf as the current member's object value.</summary>
    /// <param name="writer">The active writer.</param>
    private static void WriteLeaf(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityLeaf)));
        writer.WriteEndObject();
    }

    /// <summary>Writes the namespace-observing extension into the current object's Scope member.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="type">The current object's schema type.</param>
    private static void WriteScope(XamlObjectWriter writer, XamlType type)
    {
        writer.WriteStartMember(type.GetMember(nameof(XamlGetObjectCompletionParityLeaf.Scope)));
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityScopeExtension)));
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Checks the source-defined duplicate member metadata and current coordinates.</summary>
    /// <param name="failure">The duplicate-member failure.</param>
    /// <param name="writer">The active writer.</param>
    /// <param name="member">The member that already has a value.</param>
    /// <param name="line">The current source line.</param>
    /// <param name="position">The current source position.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDuplicate(XamlDuplicateMemberException failure, XamlObjectWriter writer, XamlMember member, int line, int position)
    {
        await Assert.That(failure.DuplicateMember).IsSameReferenceAs(member);
        await Assert.That(failure.ParentType).IsSameReferenceAs(writer.SchemaContext.GetXamlType(typeof(XamlGetObjectCompletionParityHolder)));
        await Assert.That(failure.LineNumber).IsEqualTo(line);
        await Assert.That(failure.LinePosition).IsEqualTo(position);
    }
}
