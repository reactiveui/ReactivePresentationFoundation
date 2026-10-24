// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using System.Xaml.Schema;

namespace RpfNativeContentSerializationProbe;

/// <summary>Checks public content metadata and actual XAML graphs without concrete framework roots.</summary>
internal static class Program
{
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string DocumentsNamespace = "System.Windows.Documents.";

    private static void Main(string[] args)
    {
        var owner = args.Length == 2 ? args[0] : throw new ArgumentException("Supply owner and reflected or known schema mode.");
        Require(new[] { "TextBlock", "Paragraph", "FlowDocument", "Span", "Bold", "Italic", "Underline", "Section" }.Contains(owner), "unknown owner");
        var mode = args[1];
        Require(mode is "reflected" or "known", "unknown schema mode");
        var blockOwner = owner is "FlowDocument" or "Section";
        var memberName = blockOwner ? "Blocks" : "Inlines";
        var ownerFullName = (owner == "TextBlock" ? "System.Windows.Controls." : DocumentsNamespace) + owner;
        var text = owner + " content text";
        var content = "<Run>" + text + "</Run>";
        if (blockOwner)
        {
            content = "<Paragraph>" + content + "</Paragraph>";
        }

        // Parsing is the first framework operation. No concrete document/control type or getter
        // is referenced, constructed or rooted in this executable.
        var parsed = XamlReader.Parse("<" + owner + " xmlns=\"" + PresentationNamespace + "\">" + content + "</" + owner + ">");
        Require(parsed is DependencyObject, "root must be a DependencyObject");
        var root = (DependencyObject)parsed;
        var graph = new List<string>();
        var nodes = new List<DependencyObject>();
        Visit(root, graph, nodes, 0);
        var expected = new List<string> { "0:" + ownerFullName };
        if (blockOwner)
        {
            expected.Add("1:" + DocumentsNamespace + "Paragraph");
        }

        var runDepth = blockOwner ? 2 : 1;
        expected.Add(runDepth + ":" + DocumentsNamespace + "Run|" + text);
        expected.Add((runDepth + 1) + ":System.String|" + text);
        Require(graph.SequenceEqual(expected), "graph mismatch: " + string.Join(" > ", graph));
        Console.WriteLine("GRAPH " + owner + ": " + string.Join(" > ", graph));

        var schemaType = XamlReader.GetWpfSchemaContext().GetXamlType(new XamlTypeName(PresentationNamespace, owner));
        Require(schemaType is not null && !schemaType.IsUnknown, "owner schema must be known");
        Require(schemaType!.UnderlyingType.FullName == ownerFullName, "owner schema identity mismatch");
        var member = schemaType.GetMember(memberName);
        Require(member is not null && !member.IsUnknown, "content member must be known");
        Require(member!.Name == memberName, "content member name mismatch");
        var declaringOwner = mode == "reflected" && owner is "Bold" or "Italic" or "Underline" ? DocumentsNamespace + "Span" : ownerFullName;
        Require(member.DeclaringType.UnderlyingType.FullName == declaringOwner, "content declaring owner mismatch: " + member.DeclaringType.UnderlyingType.FullName);
        Require(schemaType.ContentProperty is not null && schemaType.ContentProperty.Name == memberName, "content property schema mismatch");
        Require(member.IsReadOnly && !member.IsWriteOnly && member.IsReadPublic && !member.IsWritePublic,
            "collection must be publicly readable and read-only");
        var collectionFullName = DocumentsNamespace + (blockOwner ? "BlockCollection" : "InlineCollection");
        Require(member.Type.UnderlyingType.FullName == collectionFullName && member.Type.IsCollection, "collection schema type mismatch");
        var collection = member.Invoker.GetValue(root);
        Require(collection is IEnumerable && collection.GetType().FullName == collectionFullName, "actual collection type mismatch");
        Require(ReferenceEquals(collection, member.Invoker.GetValue(root)), "getter must retain collection identity");
        Require(ReferenceEquals(collection, schemaType.ContentProperty!.Invoker.GetValue(root)), "content-property getter must select same collection");
        var children = ((IEnumerable)collection).Cast<object>().ToArray();
        Require(children.Length == 1 && ReferenceEquals(children[0], nodes[1]), "getter collection must contain exact parsed logical child");
        Console.WriteLine($"METADATA {owner}: owner={member.DeclaringType.UnderlyingType.FullName}; member={member.Name}; type={member.Type.UnderlyingType.FullName}; readOnly={member.IsReadOnly}; publicRead={member.IsReadPublic}; publicWrite={member.IsWritePublic}; getter identity=True; serialization={member.SerializationVisibility}");
        Require(member.SerializationVisibility == DesignerSerializationVisibility.Content, "content serialization must be Content; actual=" + member.SerializationVisibility);
        Require(schemaType.ContentProperty.SerializationVisibility == DesignerSerializationVisibility.Content, "content-property serialization must be Content");
        Console.WriteLine($"PASS {owner} ({mode}): serialization=Content; expected declaring owner/read-only collection/getter identity; nodes={graph.Count}; actual graph text={text}");
    }

    private static void Visit(DependencyObject node, List<string> graph, List<DependencyObject> nodes, int depth)
    {
        Require(depth < 16 && graph.Count < 32, "unexpected graph depth/cycle");
        nodes.Add(node);
        var fullName = node.GetType().FullName ?? throw new InvalidOperationException("Node has no FullName.");
        if (fullName == DocumentsNamespace + "Run")
        {
            DependencyProperty? textProperty = null;
            var values = node.GetLocalValueEnumerator();
            while (values.MoveNext())
            {
                var property = values.Current.Property;
                if (property.Name == "Text" && property.OwnerType.FullName == DocumentsNamespace + "Run")
                {
                    Require(textProperty is null, "duplicate Run text property");
                    textProperty = property;
                }
            }

            Require(textProperty is not null, "parsed Run lacks its local Text DP");
            var text = node.GetValue(textProperty!);
            Require(text is string, "Run Text DP must contain string");
            fullName += "|" + (string)text;
        }

        graph.Add(depth + ":" + fullName);
        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is DependencyObject dependencyChild)
            {
                Visit(dependencyChild, graph, nodes, depth + 1);
            }
            else
            {
                Require(child is string, "unexpected logical child type");
                graph.Add((depth + 1) + ":System.String|" + (string)child);
            }
        }
    }

    private static void Require(bool condition, string operation)
    {
        if (!condition)
        {
            throw new InvalidOperationException(operation);
        }
    }
}
