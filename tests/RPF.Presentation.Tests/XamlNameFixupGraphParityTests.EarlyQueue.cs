// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks captured values in the early name-resolution queue.</summary>
/// <remarks>
/// WPF NameFixupGraph.ResolveDependenciesTo assigns ReferencedObject and enqueues every
/// matching token before the writer processes the pending queue. Expectations derive from
/// dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
/// System.Xaml/System/Xaml/Context/NameFixupGraph.cs. These checks are source-derived
/// and are not native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Early direct fixups retain the queued object after a setter changes its name.</summary>
    /// <param name="rebind">Whether the first setter replaces the removed name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EarlySameNameDirectFixupsCaptureObjectBeforeSetters(bool rebind)
    {
        var names = new NameScope();
        var replacement = new object();
        var assignments = new NameBucketLifecycleRoot
        {
            OnFirstAssignment = () =>
            {
                names.UnregisterName(RequestedName);
                if (!rebind)
                {
                    return;
                }

                names.RegisterName(RequestedName, replacement);
            },
        };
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

            // The named child completed before the root's final name-resolution pass.
            await Assert.That(original).IsNotNull();
            await Assert.That(assignments.First).IsSameReferenceAs(original);
            await Assert.That(assignments.Second).IsSameReferenceAs(original);
            await Assert.That(assignments.FirstAssignments).IsEqualTo(1);
            await Assert.That(assignments.SecondAssignments).IsEqualTo(1);
            await Assert.That(names.FindName(RequestedName)).IsSameReferenceAs(rebind ? replacement : null);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(root.Trigger).IsSameReferenceAs(original);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the assignments that queue references for early resolution.</summary>
    /// <param name="writer">The active XAML object writer.</param>
    /// <param name="type">The root XAML type.</param>
    private static void WriteEarlyQueueAssignments(XamlObjectWriter writer, XamlType type)
    {
        var assignmentsType = writer.SchemaContext.GetXamlType(typeof(NameBucketLifecycleRoot));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(EarlyQueueRoot.Assignments)));
        writer.WriteGetObject();
        writer.WriteStartMember(assignmentsType.GetMember(nameof(NameBucketLifecycleRoot.First)));
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        writer.WriteStartMember(assignmentsType.GetMember(nameof(NameBucketLifecycleRoot.Second)));
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Composes direct setters with a separately completed named child.</summary>
    public sealed class EarlyQueueRoot
    {
        /// <summary>Gets or sets the direct assignment observations.</summary>
        public NameBucketLifecycleRoot Assignments { get; set; } = new();

        /// <summary>Gets or sets the child that triggers early dependency resolution.</summary>
        public object? Trigger { get; set; }
    }
}
