// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;
using System.Xaml.Schema;

namespace RpfNativeSectionPasteProbe;

/// <summary>Operational public-XAML graph and CLR bool probe without concrete document roots.</summary>
internal static class Program
{
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string DocumentsNamespace = "System.Windows.Documents.";
    private const string PasteProperty = "HasTrailingParagraphBreakOnPaste";

    private static void Main(string[] args)
    {
        var name = args.Length == 1 ? args[0] : throw new ArgumentException("Supply one case name.");
        var (attributes, expectedValue, nested) = name switch
        {
            "section-default" => (string.Empty, true, false),
            "section-true" => (" HasTrailingParagraphBreakOnPaste=\"True\"", true, false),
            "section-false" => (" HasTrailingParagraphBreakOnPaste=\"False\"", false, false),
            "section-nested-false" => (" HasTrailingParagraphBreakOnPaste=\"True\"", true, true),
            _ => throw new ArgumentException("Unknown case: " + name),
        };
        var content = nested
            ? "<Section HasTrailingParagraphBreakOnPaste=\"False\"><Paragraph><Run>nested text</Run></Paragraph></Section>"
            : "<Paragraph><Run>section text</Run></Paragraph>";
        var xaml = "<Section xmlns=\"" + PresentationNamespace + "\"" + attributes + ">" + content + "</Section>";

        // First framework operation is public parsing; no framework objects are constructed directly.
        var parsed = XamlReader.Parse(xaml);
        Require(parsed is DependencyObject, "root must be a DependencyObject");
        var root = (DependencyObject)parsed;
        var nodes = new List<DependencyObject>();
        var actual = new List<string>();
        Visit(root, actual, nodes, 0);
        var expected = nested
            ? new[] { "0:" + DocumentsNamespace + "Section", "1:" + DocumentsNamespace + "Section", "2:" + DocumentsNamespace + "Paragraph", "3:" + DocumentsNamespace + "Run|nested text", "4:System.String|nested text" }
            : new[] { "0:" + DocumentsNamespace + "Section", "1:" + DocumentsNamespace + "Paragraph", "2:" + DocumentsNamespace + "Run|section text", "3:System.String|section text" };
        Require(actual.SequenceEqual(expected), "graph mismatch: " + string.Join(" > ", actual));

        // Resolve the public WPF schema by namespace/name strings. No Section type/getter/static
        // field, reflected accessor or DynamicDependency root is present in this executable.
        var sectionType = XamlReader.GetWpfSchemaContext().GetXamlType(new XamlTypeName(PresentationNamespace, "Section"));
        Require(sectionType is not null && !sectionType.IsUnknown, "Section schema must be known");
        var member = sectionType!.GetMember(PasteProperty);
        Require(member is not null && !member.IsUnknown, "Section paste property schema must be known");
        Require(member!.Type.UnderlyingType == typeof(bool), "paste property schema type must be Boolean");
        Require(member.SerializationVisibility == System.ComponentModel.DesignerSerializationVisibility.Hidden,
            "paste property schema serialization visibility must be Hidden");
        Require(!member.IsReadOnly && !member.IsWriteOnly && member.IsReadPublic && member.IsWritePublic,
            "paste property schema must have public read/write access");
        Require(member.Invoker.GetValue(root) is bool observed && observed == expectedValue, "parsed root bool mismatch");
        if (nested)
        {
            Require(member.Invoker.GetValue(nodes[1]) is false, "nested Section must retain false under root true");
        }

        // A second root is parsed only after the original graph/value checks. Mutating one root
        // through the schema verifies writable CLR access and per-instance state isolation.
        var fresh = XamlReader.Parse("<Section xmlns=\"" + PresentationNamespace + "\" />");
        Require(!ReferenceEquals(root, fresh), "fresh parse must produce a distinct root");
        Require(member.Invoker.GetValue(fresh) is true, "fresh root must default true");
        member.Invoker.SetValue(root, !expectedValue);
        Require(member.Invoker.GetValue(root) is bool changed && changed == !expectedValue, "schema setter must change root bool");
        Require(member.Invoker.GetValue(fresh) is true, "schema setter must not change fresh root");
        member.Invoker.SetValue(root, expectedValue);
        Require(member.Invoker.GetValue(root) is bool restored && restored == expectedValue, "schema setter must restore root bool");
        if (nested)
        {
            Require(member.Invoker.GetValue(nodes[1]) is false, "root schema setter must not change nested Section");
        }

        member.Invoker.SetValue(root, null!);
        Require(member.Invoker.GetValue(root) is false, "null assigned to Boolean must coerce to false");
        member.Invoker.SetValue(root, true);
        Require(member.Invoker.GetValue(root) is true, "explicit Boolean true must assign");
        member.Invoker.SetValue(root, false);
        Require(member.Invoker.GetValue(root) is false, "explicit Boolean false must assign");
        foreach (var invalid in new object[] { "False", 0, new object() })
        {
            try
            {
                member.Invoker.SetValue(root, invalid);
                throw new InvalidOperationException("incompatible value must throw ArgumentException");
            }
            catch (ArgumentException exception)
            {
                Require(exception.ParamName is null, "incompatible value ArgumentException must have null ParamName");
                Require(member.Invoker.GetValue(root) is false, "incompatible value must not change root");
            }
        }

        member.Invoker.SetValue(root, expectedValue);
        Require(member.Invoker.GetValue(root) is bool final && final == expectedValue, "final root value mismatch");
        Require(member.Invoker.GetValue(fresh) is true, "coercion/invalid assignments must not change fresh root");
        if (nested)
        {
            Require(member.Invoker.GetValue(nodes[1]) is false, "coercion/invalid assignments must not change nested Section");
        }

        RequireException(typeof(System.Reflection.TargetException), () => member.Invoker.GetValue(new object()));
        RequireException(typeof(System.Reflection.TargetException), () => member.Invoker.SetValue(new object(), true));
        RequireException(typeof(ArgumentNullException), () => member.Invoker.GetValue(null!), "instance");
        RequireException(typeof(ArgumentNullException), () => member.Invoker.SetValue(null!, true), "instance");
        Console.WriteLine($"PASS {name}: value={expectedValue}; Boolean public read/write; serialization=Hidden; null=>False; incompatible String/Int32/Object=>ArgumentException(null ParamName); wrong owner=>TargetException; null owner=>ArgumentNullException(instance); fresh default=True; instance isolation; nodes={actual.Count}; {string.Join(" > ", actual)}");
    }

    private static void RequireException(Type exceptionType, Action operation, string? parameter = null)
    {
        try
        {
            operation();
        }
        catch (Exception exception)
        {
            Require(exception.GetType() == exceptionType, "unexpected exception type: " + exception.GetType().FullName);
            if (exception is ArgumentException argument)
            {
                Require(argument.ParamName == parameter, "unexpected exception parameter: " + argument.ParamName);
            }

            return;
        }

        throw new InvalidOperationException("Expected exception: " + exceptionType.FullName);
    }

    private static void Visit(DependencyObject node, List<string> actual, List<DependencyObject> nodes, int depth)
    {
        Require(depth < 16 && actual.Count < 32, "unexpected graph depth/cycle");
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

        actual.Add(depth + ":" + fullName);
        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is DependencyObject dependencyChild)
            {
                Visit(dependencyChild, actual, nodes, depth + 1);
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
