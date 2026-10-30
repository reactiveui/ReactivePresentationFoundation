// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks an early resolved queue across a setter clearing the writer.</summary>
/// <remarks>
/// In dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
/// XamlObjectWriter.Clear retains _nameFixupGraph. TriggerNameResolution continues
/// draining its FIFO after ProcessNameFixup_Simple invokes the first setter;
/// each queued token already holds its ReferencedObject. These expectations
/// derive from source and are not native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A new graph started by a setter preserves older queued direct assignments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EarlyQueuedSiblingSurvivesSetterClearAndNewGraph()
    {
        var names = new NameScope();
        var assignments = new NameBucketLifecycleRoot();
        var root = new EarlyQueueRoot { Assignments = assignments };
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
            RegisterNamesOnExternalNamescope = true,
        });
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(EarlyQueueRoot));
            var secondCallsDuringCallback = -1;
            var callbackReturned = false;
            assignments.OnFirstAssignment = () =>
            {
                writer.Clear();
                names.UnregisterName(RequestedName);
                writer.WriteStartObject(type);
                secondCallsDuringCallback = assignments.SecondAssignments;
                callbackReturned = true;
            };
            WriteEarlyQueueAssignments(writer, type);
            await Assert.That(assignments.FirstAssignments).IsEqualTo(0);
            await Assert.That(assignments.SecondAssignments).IsEqualTo(0);

            writer.WriteStartMember(type.GetMember(nameof(EarlyQueueRoot.Trigger)));
            writer.WriteStartObject(XamlLanguage.Object);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            var original = names.FindName(RequestedName);
            writer.WriteEndObject();

            await Assert.That(callbackReturned).IsTrue();
            await Assert.That(secondCallsDuringCallback).IsEqualTo(0);
            await Assert.That(original).IsNotNull();
            await Assert.That(names.FindName(RequestedName)).IsNull();
            await Assert.That(assignments.First).IsSameReferenceAs(original);
            await Assert.That(assignments.Second).IsSameReferenceAs(original);
            await Assert.That(assignments.FirstAssignments).IsEqualTo(1);
            await Assert.That(assignments.SecondAssignments).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }
}
