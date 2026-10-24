// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;

namespace RpfNativeSpanSectionGraphProbe;

/// <summary>Operational public-XAML graph probe without concrete content getter roots.</summary>
internal static class Program
{
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string DocumentsNamespace = "System.Windows.Documents.";

    private static void Main(string[] args)
    {
        // First framework operation is public parsing. No framework objects are constructed directly.
        // Select one case per fresh process to prevent prior parses warming schema caches.
        var name = args.Length == 1 ? args[0] : throw new ArgumentException("Supply one case name.");
        var (xaml, expected) = name switch
        {
            "span-run" => ("<Span><Run>span text</Run></Span>", InlineGraph("Span", "span text")),
            "bold-run" => ("<Bold><Run>bold text</Run></Bold>", InlineGraph("Bold", "bold text")),
            "italic-run" => ("<Italic><Run>italic text</Run></Italic>", InlineGraph("Italic", "italic text")),
            "underline-run" => ("<Underline><Run>underline text</Run></Underline>", InlineGraph("Underline", "underline text")),
            "section-paragraph-run" => ("<Section><Paragraph><Run>section text</Run></Paragraph></Section>", new[] { "0:" + DocumentsNamespace + "Section", "1:" + DocumentsNamespace + "Paragraph", "2:" + DocumentsNamespace + "Run|section text", "3:System.String|section text" }),
            "fullynested-flowdocument-section-paragraph-bold-run" => ("<FlowDocument><Section><Paragraph><Bold><Run>nested text</Run></Bold></Paragraph></Section></FlowDocument>", new[] { "0:" + DocumentsNamespace + "FlowDocument", "1:" + DocumentsNamespace + "Section", "2:" + DocumentsNamespace + "Paragraph", "3:" + DocumentsNamespace + "Bold", "4:" + DocumentsNamespace + "Run|nested text", "5:System.String|nested text" }),
            "span-explicit" => ("<Span><Span.Inlines><Run>explicit text</Run></Span.Inlines></Span>", InlineGraph("Span", "explicit text")),
            "section-explicit" => ("<Section><Section.Blocks><Paragraph><Run>explicit section</Run></Paragraph></Section.Blocks></Section>", new[] { "0:" + DocumentsNamespace + "Section", "1:" + DocumentsNamespace + "Paragraph", "2:" + DocumentsNamespace + "Run|explicit section", "3:System.String|explicit section" }),
            _ => throw new ArgumentException("Unknown case: " + name),
        };

        // Add xmlns only on the root without otherwise changing fixture whitespace.
        var position = xaml.IndexOf('>');
        xaml = xaml.Insert(position, " xmlns=\"" + PresentationNamespace + "\"");
        var parsed = XamlReader.Parse(xaml);
        Require(parsed is DependencyObject, "root must be a DependencyObject");
        var root = (DependencyObject)parsed;
        Require(root.GetType().FullName == expected[0].Split('|')[0][2..], "root FullName mismatch");
        var actual = new List<string>();
        Visit(root, actual, 0);
        Require(actual.Count == expected.Length, $"{name}: expected {expected.Length} graph nodes, observed {actual.Count}: {string.Join(" > ", actual)}");
        for (var index = 0; index < expected.Length; index++)
        {
            Require(actual[index] == expected[index], $"{name}: node {index}: expected '{expected[index]}', observed '{actual[index]}'");
        }

        Console.WriteLine($"PASS {name}: nodes={actual.Count}; {string.Join(" > ", actual)}");
    }

    private static string[] InlineGraph(string root, string text) =>
        ["0:" + DocumentsNamespace + root, "1:" + DocumentsNamespace + "Run|" + text, "2:System.String|" + text];

    private static void Visit(DependencyObject node, List<string> actual, int depth)
    {
        Require(depth < 16 && actual.Count < 32, "unexpected graph depth/cycle");
        var fullName = node.GetType().FullName ?? throw new InvalidOperationException("Node has no FullName.");
        if (fullName == DocumentsNamespace + "Run")
        {
            // Discover the registered DP from the parsed object's local values; do not root Run.Text
            // or its static identifier. The parser must have installed the nonempty text itself.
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

        actual.Add(depth + ":" + fullName);
        // Explicit DependencyObject overload examines actual logical children, never CLR collections.
        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is DependencyObject dependencyChild)
            {
                Visit(dependencyChild, actual, depth + 1);
            }
            else
            {
                Require(child is string, "unexpected logical child type");
                actual.Add((depth + 1) + ":System.String|" + (string)child);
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
