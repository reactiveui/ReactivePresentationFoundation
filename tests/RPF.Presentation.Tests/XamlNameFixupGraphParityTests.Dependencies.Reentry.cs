// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks cycle completion and initialization callback reentry.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A root collection can contain a direct reference to itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootCollectionSelfReferenceCompletesPendingAdd()
    {
        var items = new List<object>();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = items });
        try
        {
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(List<object>)));
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue("selfCollection");
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Items);
            WriteCollectionReference(writer, "selfCollection");
            writer.WriteEndMember();
            await Assert.That(items.Count).IsEqualTo(0);
            writer.WriteEndObject();
            await Assert.That(items.Count).IsEqualTo(1);
            await Assert.That(items[0]).IsSameReferenceAs(items);
            await Assert.That(writer.Result).IsSameReferenceAs(items);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Deferred child EndInit can complete another object without initializing twice.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredChildEndInitReentryCompletesOnce()
    {
        var root = new DependencyNode();
        DependencyNode? child = null;
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not DependencyNode node || ReferenceEquals(node, root))
                {
                    return;
                }

                child = node;
            },
        });
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
            WriteCollectionReference(writer, RequestedName);
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            await Assert.That(child).IsNotNull();
            child!.OnEnd = () =>
            {
                writer.WriteEndMember();
                writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Probe)));
                writer.WriteStartObject(XamlLanguage.Object);
                writer.WriteEndObject();
                writer.WriteEndMember();
            };
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Trigger)));
            writer.WriteStartObject(XamlLanguage.Object);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(child.EndCalls).IsEqualTo(1);
            await Assert.That(root.EndCalls).IsEqualTo(0);
            await Assert.That(root.Probe).IsNotNull();
            writer.WriteEndObject();
            await Assert.That(child.EndCalls).IsEqualTo(1);
            await Assert.That(root.EndCalls).IsEqualTo(1);
            await Assert.That(child.Value).IsSameReferenceAs(root.Trigger);
        }
        finally
        {
            writer.Clear();
        }
    }
}
