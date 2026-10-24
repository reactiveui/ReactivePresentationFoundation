// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;

namespace RpfNativeContentGraphProbe;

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
            "run-text" => ("<Run>root text</Run>", new[] { "0:" + DocumentsNamespace + "Run|root text", "1:System.String|root text" }),
            "textblock-run" => ("<TextBlock><Run>child text</Run></TextBlock>", new[] { "0:System.Windows.Controls.TextBlock", "1:" + DocumentsNamespace + "Run|child text", "2:System.String|child text" }),
            "textblock-mixed" => ("<TextBlock>before<Run>middle</Run>after</TextBlock>", new[] { "0:System.Windows.Controls.TextBlock", "1:" + DocumentsNamespace + "Run|before", "2:System.String|before", "1:" + DocumentsNamespace + "Run|middle", "2:System.String|middle", "1:" + DocumentsNamespace + "Run|after", "2:System.String|after" }),
            "textblock-explicit" => ("<TextBlock><TextBlock.Inlines><Run>explicit text</Run></TextBlock.Inlines></TextBlock>", new[] { "0:System.Windows.Controls.TextBlock", "1:" + DocumentsNamespace + "Run|explicit text", "2:System.String|explicit text" }),
            "paragraph-run" => ("<Paragraph><Run>paragraph text</Run></Paragraph>", new[] { "0:" + DocumentsNamespace + "Paragraph", "1:" + DocumentsNamespace + "Run|paragraph text", "2:System.String|paragraph text" }),
            "flowdocument-paragraph-run" => ("<FlowDocument><Paragraph><Run>document text</Run></Paragraph></FlowDocument>", new[] { "0:" + DocumentsNamespace + "FlowDocument", "1:" + DocumentsNamespace + "Paragraph", "2:" + DocumentsNamespace + "Run|document text", "3:System.String|document text" }),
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
