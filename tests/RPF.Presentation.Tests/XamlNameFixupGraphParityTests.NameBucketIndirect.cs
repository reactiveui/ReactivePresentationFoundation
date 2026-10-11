// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks indirect dependencies contributing to direct name bucket order.</summary>
/// <remarks>
/// WPF NameFixupGraph.AddDependency indexes every NeededNames entry, including non-direct
/// tokens. GetRemainingSimpleFixups snapshots those name keys before skipping non-direct
/// tokens. CompleteNameReferences throws missing direct references before reparsing.
/// Expectations derive from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d
/// and are source-derived checks, not native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>An indirect token establishes bucket order before later direct tokens.</summary>
    /// <param name="retrieved">Whether items populate a retrieved read-only collection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IndirectNeededNamesEstablishDirectDiagnosticBucketOrder(bool retrieved)
    {
        var holder = new CollectionFixupRoot();
        var observations = new NameBucketIndirectState();
        using var writer = CreateCollectionWriter(holder, new(), retrieved);
        try
        {
            StartCollectionItems(writer, retrieved);
            var type = writer.SchemaContext.GetXamlType(typeof(NameBucketIndirectExtension));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(NameBucketIndirectExtension.State)));
            writer.WriteValue(observations);
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.SetLineInfo(FirstUnresolvedLine, 0);
            WriteCollectionReference(writer, RequestedName);
            writer.SetLineInfo(SecondUnresolvedLine, 0);
            WriteCollectionReference(writer, SecondCollectionName);
            writer.WriteEndMember();
            writer.SetLineInfo(UnresolvedRootLine, UnresolvedRootColumn);

            var error = await Assert.That(() => CompleteCollectionRoot(writer, retrieved))
                .Throws<XamlObjectWriterException>();

            var expected = NameBucketDiagnostic(SecondCollectionName, SecondUnresolvedLine)
                + Environment.NewLine
                + NameBucketDiagnostic(RequestedName, FirstUnresolvedLine);
            await Assert.That(error!.Message).IsEqualTo(expected);
            await Assert.That(error.LineNumber).IsEqualTo(0);
            await Assert.That(error.LinePosition).IsEqualTo(0);
            await Assert.That(observations.Calls).IsEqualTo(1);
            await Assert.That(holder.Items.Count).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Retains extension evaluation counts without shared mutable state.</summary>
    public sealed class NameBucketIndirectState
    {
        /// <summary>Gets or sets the number of ProvideValue calls.</summary>
        public int Calls { get; set; }
    }

    /// <summary>Requests two indirect names in reverse order to later direct references.</summary>
    public sealed class NameBucketIndirectExtension : MarkupExtension
    {
        /// <summary>Gets or sets the observations retained by the test.</summary>
        public NameBucketIndirectState? State { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            State!.Calls++;
            var resolver = (IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!;
            return resolver.GetFixupToken([SecondCollectionName, RequestedName], false)!;
        }
    }
}
