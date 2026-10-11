// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Source-derived first-run deferral checks; native runtime receipts are not claimed.</summary>
/// <remarks>Pinned WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
/// XamlObjectWriter.cs lines 433-478, 1498-1513 and 2535-2587.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The namespace retained by deferred service contexts.</summary>
    private const string DeferredMarkupNamespace = "urn:deferred:saved";

    /// <summary>The prefix retained by deferred service contexts.</summary>
    private const string DeferredMarkupPrefix = "saved";

    /// <summary>Child fixups defer initialization and first evaluation, including receiver dispatch.</summary>
    /// <param name="handle">Whether the receiver handles the assignment.</param>
    /// <param name="resolve">Whether the missing child becomes available.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    public async Task DeferredMarkupPropertyWaitsForChildBeforeReceiverAndParent(bool handle, bool resolve)
    {
        var state = new DeferredMarkupState { Handle = handle };
        var root = new DeferredMarkupRoot { State = state };
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
        });
        try
        {
            writer.WriteNamespace(new(DeferredMarkupNamespace, DeferredMarkupPrefix));
            var type = writer.SchemaContext.GetXamlType(typeof(DeferredMarkupRoot));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupRoot.Value)));
            WriteDeferredMarkup(writer, state);
            writer.WriteEndMember();
            await Assert.That(state.Events.Count).IsEqualTo(0);
            await Assert.That(root.Value).IsNull();
            if (!resolve)
            {
                await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(state.Events.Count).IsEqualTo(0);
                await Assert.That(root.Value).IsNull();
                return;
            }

            var expected = new object();
            names.RegisterName(RequestedName, expected);
            writer.WriteEndObject();
            await Assert.That(root.Value).IsSameReferenceAs(expected);
            await Assert.That(string.Join(",", state.Events)).IsEqualTo(handle
                ? "ExtensionEnd,Receiver,ParentEnd"
                : "ExtensionEnd,Receiver,ProvideValue,ParentEnd");
            if (!handle)
            {
                await Assert.That(state.Input).IsSameReferenceAs(expected);
                await Assert.That(state.Target).IsSameReferenceAs(root);
                await Assert.That(((MemberInfo)state.Member!).Name).IsEqualTo(nameof(DeferredMarkupRoot.Value));
                await Assert.That(state.Root).IsSameReferenceAs(root);
                await Assert.That(state.Namespace).IsEqualTo(DeferredMarkupNamespace);
                await Assert.That(state.FixupsAvailable).IsFalse();
            }
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A root extension's delayed first result replaces the retained extension instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredMarkupRootReplacesResultAfterChildResolution()
    {
        var state = new DeferredMarkupState();
        var expected = new object();
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { ExternalNameScope = names });
        try
        {
            writer.WriteNamespace(new(DeferredMarkupNamespace, DeferredMarkupPrefix));
            var type = writer.SchemaContext.GetXamlType(typeof(DeferredMarkupExtension));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.State)));
            writer.WriteValue(state);
            writer.WriteEndMember();
            writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.Input)));
            WriteCollectionReference(writer, RequestedName);
            writer.WriteEndMember();
            await Assert.That(state.Events.Count).IsEqualTo(0);
            names.RegisterName(RequestedName, expected);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsSameReferenceAs(expected);
            await Assert.That(state.Input).IsSameReferenceAs(expected);
            await Assert.That(string.Join(",", state.Events)).IsEqualTo("ExtensionEnd,ProvideValue");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A deferred collection item reserves its position ahead of a concrete sibling.</summary>
    /// <param name="retrieved">Whether the collection is retrieved through its owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredMarkupCollectionItemKeepsConcreteSiblingOrder(bool retrieved)
    {
        const int expectedItems = 2;
        var state = new DeferredMarkupState();
        var holder = new CollectionFixupRoot();
        var names = new NameScope();
        using var writer = CreateCollectionWriter(holder, names, retrieved);
        try
        {
            writer.WriteNamespace(new(DeferredMarkupNamespace, DeferredMarkupPrefix));
            StartCollectionItems(writer, retrieved);
            WriteDeferredMarkup(writer, state);
            var sibling = new object();
            writer.WriteValue(sibling);
            writer.WriteEndMember();
            await Assert.That(state.Events.Count).IsEqualTo(0);
            await Assert.That(holder.Items.Count).IsEqualTo(0);
            var expected = new object();
            names.RegisterName(RequestedName, expected);
            CompleteCollectionRoot(writer, retrieved);
            await Assert.That(holder.Items.Count).IsEqualTo(expectedItems);
            await Assert.That(holder.Items[0]).IsSameReferenceAs(expected);
            await Assert.That(holder.Items[1]).IsSameReferenceAs(sibling);
            await Assert.That(state.Input).IsSameReferenceAs(expected);
            await Assert.That(string.Join(",", state.Events)).IsEqualTo("ExtensionEnd,ProvideValue");
        }
        finally
        {
            writer.Clear();
        }
    }
}
