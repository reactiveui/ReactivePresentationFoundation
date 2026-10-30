// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks live name lookup between direct fixups in the same bucket.</summary>
/// <remarks>
/// WPF NameFixupGraph.GetRemainingSimpleFixups yields each direct token separately;
/// XamlObjectWriter.CompleteNameReferences calls ResolveName immediately before processing
/// each yielded token. Expectations derive from dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d and are not native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A setter's external name change affects the next token in that name bucket.</summary>
    /// <param name="rebind">Whether the setter replaces the name after removing it.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SameNameDirectFixupsResolveAfterPrecedingSetter(bool rebind)
    {
        var names = new NameScope();
        var initial = new object();
        var replacement = new object();
        var root = new NameBucketLifecycleRoot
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
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
        });
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(NameBucketLifecycleRoot));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(NameBucketLifecycleRoot.First)));
            WriteCollectionReference(writer, RequestedName);
            writer.WriteEndMember();
            writer.WriteStartMember(type.GetMember(nameof(NameBucketLifecycleRoot.Second)));
            WriteCollectionReference(writer, RequestedName);
            writer.WriteEndMember();
            names.RegisterName(RequestedName, initial);

            if (rebind)
            {
                writer.WriteEndObject();
                await Assert.That(root.Second).IsSameReferenceAs(replacement);
                await Assert.That(root.SecondAssignments).IsEqualTo(1);
            }
            else
            {
                await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(root.Second).IsNull();
                await Assert.That(root.SecondAssignments).IsEqualTo(0);
            }

            await Assert.That(root.First).IsSameReferenceAs(initial);
            await Assert.That(root.FirstAssignments).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Composes a name mutation callback with direct assignment observations.</summary>
    public sealed class NameBucketLifecycleRoot
    {
        /// <summary>Gets or sets the callback invoked by the first reference assignment.</summary>
        public Action? OnFirstAssignment { get; set; }

        /// <summary>Gets or sets the first direct reference.</summary>
        public object? First
        {
            get;
            set
            {
                field = value;
                FirstAssignments++;
                OnFirstAssignment?.Invoke();
            }
        }

        /// <summary>Gets or sets the second direct reference.</summary>
        public object? Second
        {
            get;
            set
            {
                field = value;
                SecondAssignments++;
            }
        }

        /// <summary>Gets the number of first-property setter calls.</summary>
        public int FirstAssignments { get; private set; }

        /// <summary>Gets the number of second-property setter calls.</summary>
        public int SecondAssignments { get; private set; }
    }
}
