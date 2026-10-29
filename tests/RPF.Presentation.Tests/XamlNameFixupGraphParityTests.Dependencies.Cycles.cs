// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks collection cycles against pinned WPF name-fixup graph traversal.</summary>
/// <remarks>Source-derived from WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d
/// NameFixupGraph final object-dependency traversal, which revisits cycle edges.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A root and its nested collection can contain references to each other.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoCollectionCycleCompletesPendingAdds()
    {
        var root = new List<object>();
        List<object>? child = null;
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not List<object> items || ReferenceEquals(items, root))
                {
                    return;
                }

                child = items;
            },
        });
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(List<object>));
            writer.WriteStartObject(type);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue("collectionCycleRoot");
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Items);
            writer.WriteStartObject(type);
            writer.WriteStartMember(XamlLanguage.Items);
            WriteCollectionReference(writer, "collectionCycleRoot");
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            await Assert.That(child).IsNotNull();
            await Assert.That(root.Count).IsEqualTo(0);
            await Assert.That(child!.Count).IsEqualTo(0);
            writer.WriteEndObject();
            await Assert.That(root.Count).IsEqualTo(1);
            await Assert.That(child.Count).IsEqualTo(1);
            await Assert.That(root[0]).IsSameReferenceAs(child);
            await Assert.That(child[0]).IsSameReferenceAs(root);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }
}
