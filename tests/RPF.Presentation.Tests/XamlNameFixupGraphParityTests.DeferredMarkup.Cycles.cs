// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks first-run dependency cycles before invoking user markup extension code.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A markup extension cannot await the owner that is waiting for its provided value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredMarkupReferenceToOwnerRejectsCycleBeforeProvideValue()
    {
        const string ownerName = "deferredMarkupCycleOwner";
        var state = new DeferredMarkupState();
        var root = new DependencyNode();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var ownerType = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            writer.WriteStartObject(ownerType);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(ownerName);
            writer.WriteEndMember();
            writer.WriteStartMember(ownerType.GetMember(nameof(DependencyNode.Value)));
            var extensionType = writer.SchemaContext.GetXamlType(typeof(DeferredMarkupExtension));
            writer.WriteStartObject(extensionType);
            writer.WriteStartMember(extensionType.GetMember(nameof(DeferredMarkupExtension.State)));
            writer.WriteValue(state);
            writer.WriteEndMember();
            writer.WriteStartMember(extensionType.GetMember(nameof(DeferredMarkupExtension.Input)));
            WriteCollectionReference(writer, ownerName);
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            await Assert.That(state.Events.Contains("ProvideValue")).IsFalse();
            await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(state.Events.Contains("ProvideValue")).IsFalse();
            await Assert.That(root.EndCalls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }
}
